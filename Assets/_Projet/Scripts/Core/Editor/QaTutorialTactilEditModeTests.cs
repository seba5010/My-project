#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para QA_TUTORIAL_TACTIL:
    /// controles táctiles/joystick en móvil vs teclas/clic en PC,
    /// punteros hacia botones del HUD actual (openCloseButton / PhoneTab / Tile_Tienda),
    /// acciones completadas antes de tiempo sin bloqueo,
    /// higiene de raycasts (R20) en pergamino y botones Siguiente/Saltar,
    /// y bloqueo de salida con aviso "Termina el tutorial para salir a Vicuña".
    /// </summary>
    [Category("QA_TUTORIAL_TACTIL")]
    public class QaTutorialTactilEditModeTests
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

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private const string TutorialCompletedPrefKey = "VillaDelChef_TutorialCompleted";

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<ScriptableObject> createdAssets = new List<ScriptableObject>();

        private bool previousSimulateMobile;
        private bool previousMemoryMode;
        private bool hadOriginalTutorialPref;
        private int originalTutorialPrefValue;
        private SaveManager previousSaveManager;
        private InventoryManager previousInventoryManager;
        private TutorialManager previousTutorialManager;
        private TutorialUI previousTutorialUI;
        private TutorialTargetIndicator previousIndicator;
        private HUDController previousHud;
        private RestaurantOperatingManager previousOperating;

        [SetUp]
        public void SetUp()
        {
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            previousMemoryMode = SaveManager.InMemoryFirstSession;
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", true);

            hadOriginalTutorialPref = PlayerPrefs.HasKey(TutorialCompletedPrefKey);
            originalTutorialPrefValue = PlayerPrefs.GetInt(TutorialCompletedPrefKey, 0);
            PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);

            previousSaveManager = SaveManager.ExistingInstance;
            previousInventoryManager = InventoryManager.Instance;
            previousTutorialManager = TutorialManager.Instance;
            previousTutorialUI = TutorialUI.Instance;
            previousIndicator = TutorialTargetIndicator.Instance;
            previousHud = HUDController.Instance;
            previousOperating = RestaurantOperatingManager.Instance;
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

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();

            SetStatic(typeof(SaveManager), "instance", previousSaveManager);
            SetStatic(typeof(InventoryManager), "Instance", previousInventoryManager);
            SetStatic(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetStatic(typeof(TutorialUI), "Instance", previousTutorialUI);
            SetStatic(typeof(TutorialTargetIndicator), "Instance", previousIndicator);
            SetStatic(typeof(HUDController), "Instance", previousHud);
            SetStatic(typeof(RestaurantOperatingManager), "<Instance>k__BackingField", previousOperating);

            if (hadOriginalTutorialPref) PlayerPrefs.SetInt(TutorialCompletedPrefKey, originalTutorialPrefValue);
            else PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);
            PlayerPrefs.Save();
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", previousMemoryMode);
        }

        private GameObject TrackGO(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private T TrackAsset<T>(T asset) where T : ScriptableObject
        {
            createdAssets.Add(asset);
            return asset;
        }

        private TutorialManager CreateTutorialManager(out MockSaveManager saveMgr, out InventoryManager invMgr)
        {
            var saveGO = TrackGO(new GameObject("QA_MockSave"));
            saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData
            {
                hasStartedGame = true,
                prologueCompleted = true,
                tutorialCompleted = false,
                tutorialStep = 0
            };
            SetStatic(typeof(SaveManager), "instance", saveMgr);

            var invGO = TrackGO(new GameObject("QA_Inventory"));
            invMgr = invGO.AddComponent<InventoryManager>();
            SetStatic(typeof(InventoryManager), "Instance", invMgr);

            var tmGO = TrackGO(new GameObject("QA_TutorialManager"));
            var tm = tmGO.AddComponent<TutorialManager>();
            InvokeMethod(tm, "Awake");
            InvokeMethod(tm, "Start");
            return tm;
        }

        private TutorialUI CreateTutorialUI(float width, float height)
        {
            var canvasGO = TrackGO(new GameObject("QA_TutorialCanvas", typeof(RectTransform), typeof(Canvas)));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var panelGO = new GameObject("TutorialPanel", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "Instance", ui);
            ui.EnsureVisualHierarchy();
            return ui;
        }

        [Test]
        public void MobileVsPC_InstructionsAndButtonLabels_MatchPlatform()
        {
            var tm = CreateTutorialManager(out _, out _);
            var ui = CreateTutorialUI(1080f, 1920f);

            // Móvil: joystick/tocar/botón de acción, nunca "pulsa E" ni atajos de teclado/gamepad
            MobileTouchControlsUI.simulateMobileInEditor = true;
            for (var step = TutorialStep.HarvestFirstCrop; step < TutorialStep.Completed; step++)
            {
                string msg = tm.GetMessageForStep(step);
                Assert.IsFalse(string.IsNullOrWhiteSpace(msg), step.ToString());
                ui.ShowStep(step, msg);
                Assert.AreEqual(msg, ui.instructionText.text);
                StringAssert.DoesNotContain("pulsa E", msg);
                StringAssert.DoesNotContain("WASD", msg);
                StringAssert.DoesNotContain("haz clic", msg.ToLowerInvariant());
                StringAssert.DoesNotContain("N / X", ui.nextButton.GetComponentInChildren<Text>().text);
                StringAssert.DoesNotContain("Enter / A", ui.nextButton.GetComponentInChildren<Text>().text);
                StringAssert.DoesNotContain("Retroceso / LB", ui.skipButtonText.text);
            }
            StringAssert.Contains("joystick", tm.GetMessageForStep(TutorialStep.CookFirstDish));
            StringAssert.Contains("toca", tm.GetMessageForStep(TutorialStep.CookFirstDish).ToLowerInvariant());
            StringAssert.Contains("joystick", tm.GetMessageForStep(TutorialStep.ServeCustomer));
            StringAssert.Contains("toca", tm.GetMessageForStep(TutorialStep.ServeCustomer).ToLowerInvariant());

            // PC: clic/WASD/E y atajos de teclado/gamepad, sin pedir "toca"
            MobileTouchControlsUI.simulateMobileInEditor = false;
            string pcCook = tm.GetMessageForStep(TutorialStep.CookFirstDish);
            string pcServe = tm.GetMessageForStep(TutorialStep.ServeCustomer);
            StringAssert.Contains("pulsa E", pcCook);
            StringAssert.Contains("haz clic", pcCook.ToLowerInvariant());
            StringAssert.DoesNotContain("toca", pcCook.ToLowerInvariant());
            StringAssert.Contains("pulsa E", pcServe);
            StringAssert.Contains("haz clic", pcServe.ToLowerInvariant());
            StringAssert.DoesNotContain("toca", pcServe.ToLowerInvariant());

            ui.ShowStep(TutorialStep.ServeCustomer, pcServe);
            Assert.AreEqual(pcServe, ui.instructionText.text);
            ui.ShowStep(TutorialStep.CookFirstDish, pcCook);
            Assert.AreEqual(pcCook, ui.instructionText.text);
            StringAssert.Contains("N / X", ui.nextButton.GetComponentInChildren<Text>().text);
            StringAssert.Contains("Retroceso / LB", ui.skipButtonText.text);
            ui.ShowStep(TutorialStep.ExplainQuestsAndFinish, tm.GetMessageForStep(TutorialStep.ExplainQuestsAndFinish));
            StringAssert.Contains("Enter / A", ui.nextButton.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void TutorialTargetIndicator_PointsToOpenCloseButton_WithIgnoreLayout()
        {
            var indGO = TrackGO(new GameObject("QA_Indicator"));
            var indicator = indGO.AddComponent<TutorialTargetIndicator>();
            InvokeMethod(indicator, "Awake");
            SetStatic(typeof(TutorialTargetIndicator), "Instance", indicator);

            var hudGO = TrackGO(new GameObject("QA_HUD", typeof(RectTransform), typeof(Canvas)));
            var hud = hudGO.AddComponent<HUDController>();
            SetStatic(typeof(HUDController), "Instance", hud);

            var btnGO = new GameObject("OpenCloseBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup));
            btnGO.transform.SetParent(hudGO.transform, false);
            hud.openCloseButton = btnGO.GetComponent<Button>();

            var opGO = TrackGO(new GameObject("QA_Operating"));
            var op = opGO.AddComponent<RestaurantOperatingManager>();
            SetStatic(typeof(RestaurantOperatingManager), "<Instance>k__BackingField", op);
            typeof(RestaurantOperatingManager).GetField("<State>k__BackingField",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(op, RestaurantOperatingState.Closed);

            indicator.UpdateTargetForStep(TutorialStep.ServeCustomer);

            Assert.IsTrue(indicator.HasActiveTarget, "Debe señalar openCloseButton cuando el restaurante está cerrado.");
            Assert.IsTrue(indicator.TryGetActiveUITarget(out RectTransform uiTarget));
            Assert.AreSame(hud.openCloseButton.transform, uiTarget);

            var arrow = hud.openCloseButton.transform.Find("TutorialOpenArrow");
            Assert.IsNotNull(arrow, "Debe existir TutorialOpenArrow sobre openCloseButton.");
            var layoutElem = arrow.GetComponent<LayoutElement>();
            Assert.IsNotNull(layoutElem);
            Assert.IsTrue(layoutElem.ignoreLayout, "La flecha debe ignorar el layout del botón.");
            Assert.IsFalse(arrow.GetComponent<Image>().raycastTarget, "La flecha no debe interceptar toques.");
        }

        [Test]
        public void PrecompletedActions_DoNotSoftlockSubsequentSteps()
        {
            // Caso 1: cocinó y sirvió antes de completar el paso 0
            var tm = CreateTutorialManager(out _, out var invMgr);
            var dish = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            dish.recipeID = "rec_pre_dish";
            dish.outputIngredient = null;

            GameEvents.TriggerCookingStarted(null, dish);
            GameEvents.TriggerCustomerServed(null, true);
            Assert.AreEqual(TutorialStep.HarvestFirstCrop, tm.currentStep);

            invMgr.AddItem("ing_tomate", 1);
            GameEvents.TriggerPhoneShopDelivered("ing_tomate", 1);
            Assert.AreEqual(TutorialStep.ExplainMarketAndFarming, tm.currentStep,
                "Si ya cocinó y cobró antes de completar el paso 0, no debe quedar atrapado en CookFirstDish ni ServeCustomer.");
        }

        [Test]
        public void PreexistingCookingStation_AdvancesPastCookFirstDish()
        {
            var tm = CreateTutorialManager(out _, out var invMgr);
            var dish = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            dish.recipeID = "rec_station_dish";
            dish.outputIngredient = null;

            var stationGO = TrackGO(new GameObject("QA_CookingStation"));
            var station = stationGO.AddComponent<CookingStation>();
            station.currentState = StationState.DishReady;
            station.currentRecipe = dish;
            if (!CookingStation.allActiveStations.Contains(station))
            {
                CookingStation.allActiveStations.Add(station);
            }

            try
            {
                invMgr.AddItem("ing_tomate", 1);
                GameEvents.TriggerPhoneShopDelivered("ing_tomate", 1);
                Assert.AreEqual(TutorialStep.ServeCustomer, tm.currentStep,
                    "Si ya hay un plato listo o cocinándose en la estación, no debe pedir cocinar otra vez.");
            }
            finally
            {
                CookingStation.allActiveStations.Remove(station);
            }
        }

        [Test]
        public void RaycastHygiene_ParchmentOff_NextAndSkipButtonsWorkOnTap()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var tm = CreateTutorialManager(out _, out _);
            var ui = CreateTutorialUI(1080f, 1920f);
            ui.RefreshTutorialPresentation();

            Assert.IsFalse(ui.innerParchment.raycastTarget, "El pergamino no debe bloquear toques (R20).");
            Assert.IsFalse(ui.panelBackground.raycastTarget, "El marco no debe bloquear toques (R20).");
            Assert.IsTrue(ui.nextButton.GetComponent<Image>().raycastTarget, "Siguiente debe recibir toques.");
            Assert.IsTrue(ui.skipButton.GetComponent<Image>().raycastTarget, "Saltar debe recibir toques.");

            ui.nextButton.onClick.Invoke();
            Assert.AreEqual(TutorialStep.CookFirstDish, tm.currentStep, "El toque en Siguiente debe avanzar el paso.");

            ui.skipButton.onClick.Invoke();
            Assert.IsTrue(tm.isTutorialActive, "El primer toque en Saltar pide confirmación.");
            ui.skipButton.onClick.Invoke();
            Assert.IsFalse(tm.isTutorialActive, "El segundo toque en Saltar debe omitir el tutorial.");
        }

        [Test]
        public void ExitDoorWarning_TerminaElTutorialParaSalir_BlocksWhileActive()
        {
            var tm = CreateTutorialManager(out var saveMgr, out _);
            var doorGO = TrackGO(new GameObject("Entrance_DoubleDoors"));
            var door = doorGO.AddComponent<RestaurantExitDoorTrigger>();

            Assert.IsTrue(tm.isTutorialActive);
            Assert.IsFalse(RestaurantExitDoorTrigger.IsExitAllowedByTutorial());
            Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string reason));
            Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, reason);
            Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, door.InteractionPrompt);
            Assert.IsFalse(door.TryExitToVicuna(out string blockedReason));
            Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, blockedReason);

            tm.SkipTutorial();
            Assert.IsTrue(saveMgr.CurrentSave.tutorialCompleted);
            Assert.IsTrue(RestaurantExitDoorTrigger.IsExitAllowedByTutorial());
        }

        private static void SetStatic(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var field = type.GetField(memberName, flags);
            if (field != null) { field.SetValue(null, value); return; }
            var prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, args);
        }
    }
}
#endif
