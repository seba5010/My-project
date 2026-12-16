#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-03 (Pasada móvil 20:9):
    /// 1. MobileTouchControlsUI: joystick abajo-izquierda y botón acción abajo-derecha solo en móvil, ocultos en PC (R28.1).
    /// 2. TouchInputManager: no mueve la cámara si el toque empezó sobre UI (R32).
    /// 3. Fuentes: no se dividen por escala y mínimo 14 pt en HUD, misiones y teléfono (R28.4).
    /// 4. Botón de Milagros en móvil a y=230 no tapa el joystick.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_03_MOBILE_PASS")]
    [Category("MobileAndCamera")]
    public class MobilePassL403EditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> spawnedGameObjects = new List<GameObject>();
        private readonly List<Object> spawnedObjects = new List<Object>();
        private MockSaveManager mockSave;
        private bool previousSimulateMobile;

        [SetUp]
        public void SetUp()
        {
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = false;
            spawnedGameObjects.Clear();
            spawnedObjects.Clear();

            var saveGO = Track(new GameObject("L403_MockSave"));
            mockSave = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);
            SetStaticProperty(typeof(TouchInputManager), "Instance", null);
            SetStaticProperty(typeof(CameraController2D), "Instance", null);
            SetStaticProperty(typeof(HUDController), "Instance", null);
            SetStaticProperty(typeof(QuestHUDTrackerUI), "Instance", null);
            SetStaticProperty(typeof(QuestUI), "Instance", null);
            SetStaticProperty(typeof(QuestManager), "Instance", null);
            SetStaticProperty(typeof(PhoneUIController), "Instance", null);

            foreach (var go in spawnedGameObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            spawnedGameObjects.Clear();

            foreach (var obj in spawnedObjects)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            spawnedObjects.Clear();

            PlayerPrefs.DeleteKey("TouchPad_Opacity");
            PlayerPrefs.DeleteKey("TouchPad_PosX");
            PlayerPrefs.DeleteKey("TouchPad_PosY");
            PlayerPrefs.DeleteKey("TouchPad_IsFloating");
        }

        [Test]
        public void R28_1_MobileTouchControls_BottomLeftJoystick_BottomRightAction_OnlyOnMobile_HiddenOnPC()
        {
            var canvasGO = CreateTestCanvas("L403_Canvas_R28_1", 1920f, 1080f, 1f);
            var canvas = canvasGO.GetComponent<Canvas>();

            // 1. En PC (simulateMobileInEditor = false), EnsureInstalled no debe crear ni activar controles.
            MobileTouchControlsUI.simulateMobileInEditor = false;
            Assert.IsNull(MobileTouchControlsUI.EnsureInstalled(canvas),
                "En PC, MobileTouchControlsUI.EnsureInstalled debe devolver null.");

            // Un componente preexistente en escena debe ocultarse en PC al ejecutar Awake().
            var preExistingGO = Track(new GameObject("L403_PreExistingMobileControls", typeof(RectTransform), typeof(MobileTouchControlsUI)));
            preExistingGO.transform.SetParent(canvas.transform, false);
            var preExisting = preExistingGO.GetComponent<MobileTouchControlsUI>();
            InvokePrivateMethod(preExisting, "Awake");
            Assert.IsFalse(preExistingGO.activeSelf,
                "En PC, MobileTouchControlsUI debe desactivarse (SetActive(false)) según R28.1.");

            // Limpiar instancia preexistente antes de probar móvil.
            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);
            Object.DestroyImmediate(preExistingGO);

            // 2. En móvil (simulateMobileInEditor = true), debe instalarse activo con joystick abajo-izquierda y acción abajo-derecha.
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl, "En móvil, MobileTouchControlsUI.EnsureInstalled debe devolver la instancia.");
            Track(ctrl.gameObject);

            Assert.IsTrue(ctrl.gameObject.activeSelf, "En móvil, los controles táctiles deben estar activos.");
            Assert.IsNotNull(ctrl.joystickBase, "Debe existir la base del joystick virtual.");
            Assert.IsNotNull(ctrl.joystickKnob, "Debe existir el knob del joystick virtual.");
            Assert.IsNotNull(ctrl.actionButtonRect, "Debe existir el botón circular de acción.");

            // Joystick anclado estrictamente abajo-izquierda (0, 0).
            Assert.AreEqual(Vector2.zero, ctrl.joystickBase.anchorMin, "Joystick anchorMin debe ser abajo-izquierda (0,0).");
            Assert.AreEqual(Vector2.zero, ctrl.joystickBase.anchorMax, "Joystick anchorMax debe ser abajo-izquierda (0,0).");
            Assert.AreEqual(Vector2.zero, ctrl.joystickBase.pivot, "Joystick pivot debe ser (0,0).");

            // Botón de acción anclado estrictamente abajo-derecha (1, 0).
            Assert.AreEqual(new Vector2(1f, 0f), ctrl.actionButtonRect.anchorMin, "Botón acción anchorMin debe ser abajo-derecha (1,0).");
            Assert.AreEqual(new Vector2(1f, 0f), ctrl.actionButtonRect.anchorMax, "Botón acción anchorMax debe ser abajo-derecha (1,0).");
            Assert.AreEqual(new Vector2(1f, 0f), ctrl.actionButtonRect.pivot, "Botón acción pivot debe ser (1,0).");

            // 3. Al volver a PC, EnsureInstalled debe ocultar la instancia existente.
            MobileTouchControlsUI.simulateMobileInEditor = false;
            MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsFalse(ctrl.gameObject.activeSelf, "Al pasar a PC, EnsureInstalled debe ocultar los controles táctiles.");
        }

        [Test]
        public void R32_TouchInputManager_TouchStartedOnUI_DoesNotMoveCamera_EvenWhenDraggedOffUI()
        {
            var camGO = Track(new GameObject("L403_TestCamera"));
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.pixelRect = new Rect(0f, 0f, 1920f, 1080f);

            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            InvokePrivateMethod(camCtrl, "Awake");
            Vector3 initialTargetPos = camCtrl.TargetPosition;

            var inputGO = Track(new GameObject("L403_TouchInputManager"));
            var touchMgr = inputGO.AddComponent<TouchInputManager>();
            SetPrivateField(touchMgr, "mainCamera", cam);

            // Toque inicia sobre UI (ej. joystick o botón de HUD).
            touchMgr.ProcessSingleTouch(TouchPhase.Began, new Vector2(100f, 100f), Vector2.zero, isOverUI: true);
            Assert.IsTrue(touchMgr.TouchStartedOnUI, "TouchStartedOnUI debe ser true cuando el toque comenzó sobre UI.");

            // El dedo se arrastra muy lejos y sale del rectángulo de UI hacia el mundo.
            touchMgr.ProcessSingleTouch(TouchPhase.Moved, new Vector2(500f, 350f), new Vector2(400f, 250f), isOverUI: false);

            Assert.IsTrue(camCtrl.isFollowing, "R32: Un toque que comenzó sobre UI jamás debe desacoplar/panear la cámara.");
            Assert.AreEqual(initialTargetPos, camCtrl.TargetPosition,
                "R32: La posición objetivo de la cámara no debe cambiar si el toque empezó sobre UI.");

            // Al soltar el toque, se limpia el flag para futuros toques en el mundo.
            touchMgr.ProcessSingleTouch(TouchPhase.Ended, new Vector2(500f, 350f), Vector2.zero, isOverUI: false);
            Assert.IsFalse(touchMgr.TouchStartedOnUI, "TouchStartedOnUI debe reiniciarse a false al finalizar el toque.");
        }

        [Test]
        public void R32_TouchInputManager_TouchStartedOnWorld_PansCameraNormally()
        {
            var camGO = Track(new GameObject("L403_TestCamera_World"));
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.pixelRect = new Rect(0f, 0f, 1920f, 1080f);

            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            InvokePrivateMethod(camCtrl, "Awake");
            Vector3 initialTargetPos = camCtrl.TargetPosition;

            var inputGO = Track(new GameObject("L403_TouchInputManager_World"));
            var touchMgr = inputGO.AddComponent<TouchInputManager>();
            SetPrivateField(touchMgr, "mainCamera", cam);

            // Toque inicia directamente en el mundo (fuera de UI).
            touchMgr.ProcessSingleTouch(TouchPhase.Began, new Vector2(200f, 200f), Vector2.zero, isOverUI: false);
            Assert.IsFalse(touchMgr.TouchStartedOnUI, "TouchStartedOnUI debe ser false si el toque comenzó en el mundo.");

            // Arrastrar por encima de dragThreshold debe mover la cámara.
            touchMgr.ProcessSingleTouch(TouchPhase.Moved, new Vector2(450f, 320f), new Vector2(250f, 120f), isOverUI: false);

            Assert.IsFalse(camCtrl.isFollowing, "Arrastrar desde el mundo debe activar paneo de cámara.");
            Assert.AreNotEqual(initialTargetPos, camCtrl.TargetPosition, "Arrastrar desde el mundo debe desplazar la cámara.");
        }

        [Test]
        public void R28_4_Fonts_Minimum14Pt_AndNotDividedByScale_InHUD_Quests_AndPhone()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            // 1. HUDController + RestaurantHUDPresentation: mínimo 14 pt y sin dividir por scaleFactor.
            var hudCanvasGO = CreateTestCanvas("L403_HUDCanvas", 1920f, 1080f, 2.0f);
            var hudCanvas = hudCanvasGO.GetComponent<Canvas>();

            var hudGO = Track(new GameObject("L403_HUDController", typeof(RectTransform)));
            hudGO.transform.SetParent(hudCanvasGO.transform, false);
            var hud = hudGO.AddComponent<HUDController>();
            hud.coinsText = CreateChildText(hudGO.transform, "CoinsText");
            hud.levelText = CreateChildText(hudGO.transform, "LevelText");
            hud.reputationText = CreateChildText(hudGO.transform, "ReputationText");
            hud.xpText = CreateChildText(hudGO.transform, "XPText");
            InvokePrivateMethod(hud, "ApplyCozyHUDStyle");

            Assert.GreaterOrEqual(hud.coinsText.fontSize, 14, "HUD coinsText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(hud.levelText.fontSize, 14, "HUD levelText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(hud.reputationText.fontSize, 14, "HUD reputationText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(hud.xpText.fontSize, 14, "HUD xpText debe ser >= 14 pt (R28.4).");

            var presentation = hudGO.AddComponent<RestaurantHUDPresentation>();
            SetPrivateField(presentation, "hud", hud);
            SetPrivateField(presentation, "canvas", hudCanvas);

            var sampleText = CreateChildText(hudGO.transform, "SampleStyleText");
            hudCanvas.scaleFactor = 2.0f;
            InvokePrivateMethod(presentation, "Style", sampleText, 13, Color.black, false, TextAnchor.MiddleLeft);
            int sizeAtScale2 = sampleText.fontSize;

            hudCanvas.scaleFactor = 0.5f;
            InvokePrivateMethod(presentation, "Style", sampleText, 13, Color.black, false, TextAnchor.MiddleLeft);
            int sizeAtScaleHalf = sampleText.fontSize;

            Assert.GreaterOrEqual(sizeAtScale2, 14, "RestaurantHUDPresentation.Style debe garantizar mínimo 14 pt.");
            Assert.AreEqual(sizeAtScale2, sizeAtScaleHalf,
                "R28.4: El tamaño de fuente del HUD no debe cambiar ni dividirse por canvas.scaleFactor.");

            // 2. Misiones: QuestHUDTrackerUI y tarjetas de QuestUI >= 14 pt.
            var trackerGO = Track(new GameObject("L403_QuestTracker", typeof(RectTransform)));
            trackerGO.transform.SetParent(hudCanvasGO.transform, false);
            var tracker = trackerGO.AddComponent<QuestHUDTrackerUI>();
            tracker.EnsureLayout();

            foreach (var txt in trackerGO.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(txt.fontSize, 14,
                    $"R28.4: Texto '{txt.name}' en QuestHUDTrackerUI debe ser >= 14 pt (actual: {txt.fontSize}).");
            }

            var questCanvasGO = CreateTestCanvas("L403_QuestCanvas", 1920f, 1080f, 1.5f);
            var questGO = Track(new GameObject("L403_QuestUI", typeof(RectTransform)));
            questGO.transform.SetParent(questCanvasGO.transform, false);
            var questUI = questGO.AddComponent<QuestUI>();
            var listContainer = Track(new GameObject("QuestList", typeof(RectTransform)));
            listContainer.transform.SetParent(questGO.transform, false);
            questUI.questListContainer = listContainer.transform;

            var questSO = ScriptableObject.CreateInstance<QuestSO>();
            spawnedObjects.Add(questSO);
            questSO.questID = "l403_q1";
            questSO.title = "Cocinar completos";
            questSO.description = "Prepara 2 completos italianos para el almuerzo.";
            questSO.requiredAmount = 2;
            questSO.rewardCoins = 100;
            questSO.rewardXP = 25;

            var activeQuest = new ActiveQuest { questData = questSO, currentProgress = 1, isCompleted = false };
            InvokePrivateMethod(questUI, "CreateQuestCard", activeQuest);

            foreach (var txt in listContainer.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(txt.fontSize, 14,
                    $"R28.4: Texto '{txt.name}' en QuestUI debe ser >= 14 pt (actual: {txt.fontSize}).");
            }

            // 3. Teléfono (PhoneUIController + MusicReadableFont): mínimo 14 pt y nunca dividido por escala.
            var phoneGO = Track(new GameObject("L403_PhoneUI", typeof(RectTransform)));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetPrivateField(phone, "phoneCanvas", hudCanvas);

            hudCanvas.scaleFactor = 0.5f;
            int musicSmallScale = (int)InvokePrivateMethod(phone, "MusicReadableFont", 14);
            int musicBelowMin = (int)InvokePrivateMethod(phone, "MusicReadableFont", 11);

            hudCanvas.scaleFactor = 2.0f;
            int musicLargeScale = (int)InvokePrivateMethod(phone, "MusicReadableFont", 14);

            Assert.GreaterOrEqual(musicBelowMin, 14, "R28.4: MusicReadableFont debe garantizar mínimo 14 pt.");
            Assert.AreEqual(musicSmallScale, musicLargeScale,
                "R28.4: MusicReadableFont no debe dividir el tamaño de fuente por la escala de pantalla.");

            var labelParent = Track(new GameObject("PhoneLabelParent", typeof(RectTransform)));
            labelParent.transform.SetParent(hudCanvasGO.transform, false);
            var labelRT = labelParent.GetComponent<RectTransform>();
            var smallPhoneLabel = (Text)InvokePrivateMethod(phone, "AddLabel",
                labelRT, "Estado de misión", 11, TextAnchor.MiddleLeft, Color.black, false, 20f);
            var fullPhoneLabel = (Text)InvokePrivateMethod(phone, "AddFullText",
                labelRT, "Detalle", 10, TextAnchor.MiddleLeft, Color.black, false);

            Assert.GreaterOrEqual(smallPhoneLabel.fontSize, 14, "PhoneUIController.AddLabel debe garantizar >= 14 pt.");
            Assert.GreaterOrEqual(fullPhoneLabel.fontSize, 14, "PhoneUIController.AddFullText debe garantizar >= 14 pt.");
        }

        [Test]
        public void MiracleHUDButton_MobileY230_DoesNotOverlapJoystick()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            PlayerPrefs.DeleteKey("TouchPad_PosX");
            PlayerPrefs.DeleteKey("TouchPad_PosY");

            var canvasGO = CreateTestCanvas("L403_MiracleCanvas", 1920f, 1080f, 1f);
            var canvas = canvasGO.GetComponent<Canvas>();

            // Instalar joystick virtual en su posición canónica móvil.
            var touchCtrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(touchCtrl);
            Track(touchCtrl.gameObject);
            touchCtrl.ResetToDefaultPosition();

            // Crear botón de Milagros con el mismo contrato que RestaurantBootstrap.EnsureMiracleHUDButton().
            var btnGO = Track(new GameObject("MiracleHUDButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button)));
            btnGO.transform.SetParent(canvas.transform, false);
            var miracleRT = btnGO.GetComponent<RectTransform>();
            miracleRT.sizeDelta = new Vector2(150f, 56f);
            var miracleBtn = btnGO.AddComponent<MiracleHUDButton>();
            InvokePrivateMethod(miracleBtn, "Awake");

            Assert.AreEqual(Vector2.zero, miracleRT.anchorMin, "MiracleHUDButton debe anclarse abajo-izquierda.");
            Assert.AreEqual(Vector2.zero, miracleRT.anchorMax, "MiracleHUDButton debe anclarse abajo-izquierda.");
            Assert.AreEqual(MiracleHUDButton.MobileAnchoredY, miracleRT.anchoredPosition.y, 0.001f,
                "En móvil, MiracleHUDButton debe ubicarse a y=230.");
            Assert.AreEqual(230f, miracleRT.anchoredPosition.y, 0.001f);

            Rect joystickRect = new Rect(touchCtrl.joystickBase.anchoredPosition, touchCtrl.joystickBase.sizeDelta);
            Rect miracleRect = new Rect(miracleRT.anchoredPosition, miracleRT.sizeDelta);

            Assert.IsFalse(miracleRect.Overlaps(joystickRect),
                $"El botón de Milagros {miracleRect} no debe solapar al joystick {joystickRect}.");
            Assert.Greater(miracleRect.yMin, joystickRect.yMax,
                $"El borde inferior del botón de Milagros ({miracleRect.yMin}) debe quedar estrictamente arriba del joystick ({joystickRect.yMax}).");

            // En PC debe bajar a y=16.
            miracleBtn.ApplyPlatformAnchorPosition(isMobile: false);
            Assert.AreEqual(MiracleHUDButton.DesktopAnchoredY, miracleRT.anchoredPosition.y, 0.001f,
                "En PC, MiracleHUDButton debe volver a y=16.");
        }

        private GameObject CreateTestCanvas(string name, float width, float height, float scaleFactor)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.scaleFactor = scaleFactor;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            return go;
        }

        private Text CreateChildText(Transform parent, string name)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Text)));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private GameObject Track(GameObject go)
        {
            spawnedGameObjects.Add(go);
            return go;
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            MethodInfo method = target.GetType().GetMethod(methodName, flags);
            Assert.IsNotNull(method, $"Método '{methodName}' no encontrado en {target.GetType().Name}.");
            return method.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo '{fieldName}' no encontrado en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticProperty(System.Type type, string propName, object value)
        {
            var prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
        }
    }
}
#endif
