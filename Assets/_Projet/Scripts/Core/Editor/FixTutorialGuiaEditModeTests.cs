#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para FIX_TUTORIAL_GUIA (adaptadas al tutorial de 10 pasos):
    /// - Suscripción de TutorialManager a RestaurantOperatingManager y desuscripción en OnDisable.
    /// - Instrucciones de retiro de plato y flecha hacia CookingStation en RetirarPlato cuando DishReady.
    /// - Guía del paso final ExplainQuestsAndFinish (recompensa + Misiones en el teléfono) y botón ¡A COCINAR!.
    /// - Guía de recuperación cuando un plato se quema durante el tutorial.
    /// - Tipografía >= 14 pt y resaltados con raycastTarget = false.
    /// </summary>
    [Category("VDC_FIX_TUTORIAL_GUIA")]
    public class FixTutorialGuiaEditModeTests
    {
        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private readonly List<Object> spawnedAssets = new List<Object>();
        private bool previousSimulateMobile;
        private TutorialManager previousTutorialManager;
        private RestaurantOperatingManager previousOperatingManager;
        private CustomerManager previousCustomerManager;
        private TutorialTargetIndicator previousIndicator;
        private HUDController previousHud;
        private TutorialUI previousTutorialUI;
        private List<CookingStation> previousStations;

        [SetUp]
        public void SetUp()
        {
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            previousTutorialManager = TutorialManager.Instance;
            previousOperatingManager = RestaurantOperatingManager.Instance;
            previousCustomerManager = CustomerManager.Instance;
            previousIndicator = TutorialTargetIndicator.Instance;
            previousHud = HUDController.Instance;
            previousTutorialUI = TutorialUI.Instance;
            previousStations = CookingStation.allActiveStations;
            CookingStation.allActiveStations = new List<CookingStation>();
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;
            CityAccessConfig.ClearOverrideForTests();

            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (spawnedObjects[i] != null) Object.DestroyImmediate(spawnedObjects[i]);
            }
            spawnedObjects.Clear();
            CookingStation.allActiveStations = previousStations;

            for (int i = spawnedAssets.Count - 1; i >= 0; i--)
            {
                if (spawnedAssets[i] != null) Object.DestroyImmediate(spawnedAssets[i]);
            }
            spawnedAssets.Clear();

            SetStaticProperty(typeof(TutorialManager), "Instance", previousTutorialManager);
            SetStaticProperty(typeof(RestaurantOperatingManager), "Instance", previousOperatingManager);
            SetStaticProperty(typeof(CustomerManager), "Instance", previousCustomerManager);
            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", previousIndicator);
            SetStaticProperty(typeof(HUDController), "Instance", previousHud);
            SetStaticProperty(typeof(TutorialUI), "Instance", previousTutorialUI);
        }

        private GameObject TrackGO(GameObject go)
        {
            spawnedObjects.Add(go);
            return go;
        }

        private T TrackAsset<T>(T asset) where T : Object
        {
            spawnedAssets.Add(asset);
            return asset;
        }

        private static void SetStaticProperty(System.Type type, string propertyName, object value)
        {
            var field = type.GetField($"<{propertyName}>k__BackingField",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            var backing = type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null) backing.SetValue(null, value);
        }

        private static void SetRestaurantState(RestaurantOperatingManager op, RestaurantOperatingState state, bool isOpen)
        {
            var stateField = typeof(RestaurantOperatingManager).GetField("<State>k__BackingField",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (stateField != null) stateField.SetValue(op, state);

            var openField = typeof(RestaurantOperatingManager).GetField("isOpen",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (openField != null) openField.SetValue(op, isOpen);
        }

        private TutorialManager CreateTutorialManager()
        {
            var go = TrackGO(new GameObject("Test_TutorialManager"));
            var tm = go.AddComponent<TutorialManager>();
            SetStaticProperty(typeof(TutorialManager), "Instance", tm);
            tm.isTutorialActive = true;
            return tm;
        }

        private RestaurantOperatingManager CreateOperatingManager(RestaurantOperatingState initialState, bool isOpen)
        {
            var go = TrackGO(new GameObject("Test_RestaurantOperatingManager"));
            var op = go.AddComponent<RestaurantOperatingManager>();
            SetStaticProperty(typeof(RestaurantOperatingManager), "Instance", op);
            SetRestaurantState(op, initialState, isOpen);
            return op;
        }

        [Test]
        public void ServiceStep_RefreshesBannerOnOperatingStateChange_AndUnsubscribesOnDisable()
        {
            var op = CreateOperatingManager(RestaurantOperatingState.Open, true);
            var tm = CreateTutorialManager();
            tm.currentStep = TutorialStep.TomarPedido;

            var receivedMessages = new List<string>();
            tm.OnTutorialStepChanged += (_, msg) => receivedMessages.Add(msg);
            tm.TriggerCurrentStepMessage();

            Assert.AreEqual(1, receivedMessages.Count);
            StringAssert.DoesNotContain("CERRADO", receivedMessages[0],
                "Con el local abierto no debe pedir abrirlo.");

            op.CloseRestaurant();
            Assert.AreEqual(2, receivedMessages.Count,
                "Debe refrescar el texto del banner al cerrar el local durante pasos de servicio.");
            StringAssert.Contains("CERRADO", receivedMessages[1]);

            op.OpenRestaurant();
            Assert.AreEqual(3, receivedMessages.Count,
                "Debe refrescar el texto del banner al reabrir el local durante pasos de servicio.");
            StringAssert.DoesNotContain("CERRADO", receivedMessages[2]);

            tm.gameObject.SetActive(false); // Dispara OnDisable
            typeof(TutorialManager).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(tm, null);
            op.CloseRestaurant();
            Assert.AreEqual(3, receivedMessages.Count,
                "Después de OnDisable no debe seguir recibiendo cambios de RestaurantOperatingManager.");
        }

        [Test]
        public void RetirarPlato_ExplainsHowToWithdrawDish_WhenReady()
        {
            CreateOperatingManager(RestaurantOperatingState.Open, true);
            var tm = CreateTutorialManager();
            tm.currentStep = TutorialStep.RetirarPlato;

            var stationGO = TrackGO(new GameObject("Test_ReadyStation"));
            var station = stationGO.AddComponent<CookingStation>();
            typeof(CookingStation).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(station, null);
            var recipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_test_dish_ready";
            recipe.outputIngredient = null;
            station.currentRecipe = recipe;
            station.currentState = StationState.DishReady;

            string msg = tm.GetMessageForStep(TutorialStep.RetirarPlato);
            StringAssert.Contains("cocina", msg.ToLowerInvariant());
            StringAssert.Contains("retirar", msg.ToLowerInvariant());
        }

        [Test]
        public void RetirarPlato_IndicatorPointsToCookingStation_WhenDishIsReady()
        {
            var tm = CreateTutorialManager();
            tm.currentStep = TutorialStep.RetirarPlato;
            CreateOperatingManager(RestaurantOperatingState.Open, true);

            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", null);
            var indGO = TrackGO(new GameObject("Test_Indicator"));
            var indicator = indGO.AddComponent<TutorialTargetIndicator>();
            typeof(TutorialTargetIndicator).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(indicator, null);
            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", indicator);

            var stationGO = TrackGO(new GameObject("Test_CookingStation"));
            stationGO.transform.position = new Vector3(4f, 2f, 0f);
            var station = stationGO.AddComponent<CookingStation>();
            typeof(CookingStation).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(station, null);
            var recipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_test_dish";
            recipe.outputIngredient = null;

            station.currentRecipe = recipe;
            station.currentState = StationState.DishReady;
            CollectionAssert.Contains(CookingStation.allActiveStations, station);

            indicator.UpdateTargetForStep(TutorialStep.RetirarPlato);

            Assert.IsTrue(indicator.HasActiveTarget, "Debe haber un objetivo activo cuando hay un plato listo en la estación.");
            Assert.IsTrue(indicator.TryGetActiveWorldTargetPosition(out Vector3 worldPos));
            Assert.AreEqual(stationGO.transform.position, worldPos,
                "La flecha debe apuntar a la estación de cocina cuando el plato está listo.");
        }

        [TestCase(CityAccessMode.Bloqueada, true)]
        [TestCase(CityAccessMode.Bloqueada, false)]
        [TestCase(CityAccessMode.Abierta, true)]
        [TestCase(CityAccessMode.Abierta, false)]
        public void ExplainQuestsAndFinish_ExplainsRewardAndPhoneMissions_AndShowsConfirmButton(CityAccessMode mode, bool isMobile)
        {
            var city = TrackAsset(ScriptableObject.CreateInstance<CityAccessConfig>());
            city.mode = mode;
            CityAccessConfig.SetOverrideForTests(city);
            MobileTouchControlsUI.simulateMobileInEditor = isMobile;

            var tm = CreateTutorialManager();
            string msg = tm.GetMessageForStep(TutorialStep.ExplainQuestsAndFinish);

            StringAssert.Contains("Misiones", msg);
            StringAssert.Contains("teléfono", msg.ToLowerInvariant());
            StringAssert.Contains("Abrir las puertas", msg);

            SetStaticProperty(typeof(TutorialUI), "Instance", null);
            var canvasGO = TrackGO(new GameObject("Test_FinishCanvas", typeof(RectTransform), typeof(Canvas)));
            var panelGO = new GameObject("Test_FinishTutorialUI", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var ui = panelGO.AddComponent<TutorialUI>();
            typeof(TutorialUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(ui, null);
            SetStaticProperty(typeof(TutorialUI), "Instance", ui);

            ui.ShowStep(TutorialStep.ExplainQuestsAndFinish, msg);
            Assert.IsTrue(ui.nextButton.gameObject.activeSelf, "El paso final debe mostrar el botón de confirmación.");
            Assert.IsFalse(ui.whereButton.gameObject.activeSelf, "El paso final no debe mostrar ¿DÓNDE?.");
        }

        [TestCase(CityAccessMode.Bloqueada, true)]
        [TestCase(CityAccessMode.Abierta, false)]
        public void BurntDishDuringTutorial_ExplainsCleaningAndReCooking_AndRefreshesOnEvent(CityAccessMode mode, bool isMobile)
        {
            var city = TrackAsset(ScriptableObject.CreateInstance<CityAccessConfig>());
            city.mode = mode;
            CityAccessConfig.SetOverrideForTests(city);
            MobileTouchControlsUI.simulateMobileInEditor = isMobile;

            CreateOperatingManager(RestaurantOperatingState.Open, true);
            var cmGO = TrackGO(new GameObject("Test_CustomerManager"));
            var cm = cmGO.AddComponent<CustomerManager>();
            SetStaticProperty(typeof(CustomerManager), "Instance", cm);
            var custGO = TrackGO(new GameObject("Test_WaitingCustomer"));
            var cust = custGO.AddComponent<CustomerController>();
            cust.currentState = CustomerState.WaitingForFood;
            cm.activeCustomers.Add(cust);

            var tm = CreateTutorialManager();
            tm.currentStep = TutorialStep.RetirarPlato;
            typeof(TutorialManager).GetMethod("RegisterEvents", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(tm, null);

            var stationGO = TrackGO(new GameObject("Test_BurntStation"));
            var station = stationGO.AddComponent<CookingStation>();
            typeof(CookingStation).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(station, null);
            station.currentState = StationState.Burnt;

            string received = null;
            tm.OnTutorialStepChanged += (_, msg) => received = msg;
            GameEvents.TriggerDishBurnt(station);

            Assert.IsNotNull(received, "Debe refrescar el mensaje del tutorial al quemarse un plato.");
            StringAssert.Contains("quemó", received.ToLowerInvariant());
            StringAssert.Contains("limpiarla", received.ToLowerInvariant());
            StringAssert.Contains("prepara otro", received.ToLowerInvariant());
        }

        [Test]
        public void TutorialUI_TextsAtLeast14Pt_AndHighlightsHaveRaycastTargetFalse()
        {
            var tm = CreateTutorialManager();
            tm.currentStep = TutorialStep.AbrirRestaurante;
            SetStaticProperty(typeof(TutorialUI), "Instance", null);
            var canvasGO = TrackGO(new GameObject("Test_Canvas", typeof(RectTransform), typeof(Canvas)));
            var panelGO = new GameObject("Test_TutorialUI", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var ui = panelGO.AddComponent<TutorialUI>();
            typeof(TutorialUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(ui, null);
            SetStaticProperty(typeof(TutorialUI), "Instance", ui);

            Assert.GreaterOrEqual(ui.speakerNameText.fontSize, 14);
            Assert.GreaterOrEqual(ui.stepBadgeText.fontSize, 14);
            Assert.GreaterOrEqual(ui.instructionText.fontSize, 14);
            Assert.GreaterOrEqual(ui.nextButton.GetComponentInChildren<Text>().fontSize, 14);
            Assert.GreaterOrEqual(ui.whereButton.GetComponentInChildren<Text>().fontSize, 14);
            Assert.GreaterOrEqual(ui.skipButtonText.fontSize, 14);

            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", null);
            var indGO = TrackGO(new GameObject("Test_Indicator_UI"));
            var indicator = indGO.AddComponent<TutorialTargetIndicator>();
            typeof(TutorialTargetIndicator).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(indicator, null);
            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", indicator);

            var hudGO = TrackGO(new GameObject("Test_HUD", typeof(RectTransform), typeof(Canvas)));
            var hud = hudGO.AddComponent<HUDController>();
            SetStaticProperty(typeof(HUDController), "Instance", hud);
            var btnGO = new GameObject("OpenCloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(hudGO.transform, false);
            hud.openCloseButton = btnGO.GetComponent<Button>();

            CreateOperatingManager(RestaurantOperatingState.Closed, false);
            indicator.UpdateTargetForStep(TutorialStep.AbrirRestaurante);

            Assert.IsNotNull(indicator.ActiveUIArrow);
            Assert.IsFalse(indicator.ActiveUIArrow.GetComponent<Image>().raycastTarget,
                "La flecha guía UI debe tener raycastTarget = false.");
        }
    }
}
#endif
