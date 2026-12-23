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
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de regresion para el flujo completo de primer contacto y tutorial
    /// tras los cambios del dia (cocina, ayudante, mesas, grupos, menu/pausa, EscapeRouter,
    /// botones agrandados, Texto grande, radio/musica, cargas cacheadas y pool de vapor).
    /// </summary>
    [Category("VDC_REV_TUTORIAL_HOY")]
    public class RevTutorialHoyEditModeTests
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

        private SaveManager previousSaveManager;
        private InventoryManager previousInventoryManager;
        private TutorialManager previousTutorialManager;

        private bool hadOriginalTutorialPref;
        private int originalTutorialPrefValue;
        private bool hadOriginalTextScalePref;
        private float originalTextScaleValue;

        [SetUp]
        public void SetUp()
        {
            hadOriginalTutorialPref = PlayerPrefs.HasKey(TutorialCompletedPrefKey);
            originalTutorialPrefValue = PlayerPrefs.GetInt(TutorialCompletedPrefKey, 0);
            hadOriginalTextScalePref = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            originalTextScaleValue = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);

            previousSaveManager = SaveManager.ExistingInstance;
            previousInventoryManager = InventoryManager.Instance;
            previousTutorialManager = TutorialManager.Instance;

            EscapeRouter.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
            }
            createdAssets.Clear();

            SetStatic(typeof(TutorialUI), "Instance", null);
            SetStatic(typeof(TutorialTargetIndicator), "Instance", null);
            SetStatic(typeof(PhoneUIController), "Instance", null);
            SetStatic(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetStatic(typeof(InventoryManager), "Instance", previousInventoryManager);
            SetStatic(typeof(SaveManager), "instance", previousSaveManager);

            if (hadOriginalTutorialPref)
            {
                PlayerPrefs.SetInt(TutorialCompletedPrefKey, originalTutorialPrefValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);
            }

            if (hadOriginalTextScalePref)
            {
                PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, originalTextScaleValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            }
            PlayerPrefs.Save();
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

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null)
            {
                method.Invoke(target, null);
            }
        }

        private static void SetStatic(Type type, string memberName, object value)
        {
            FieldInfo field = type.GetField(memberName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            PropertyInfo prop = type.GetProperty(memberName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
            }
        }

        [Test]
        public void NewGame_FirstContact_StartsAtPrologueAndRejectsIncompleteEntry()
        {
            string initialScene = SceneAvailability.GetInitialGameplayScene();
            Assert.IsTrue(initialScene == "03_Prologue" || initialScene == "02_Restaurant",
                "La escena inicial debe ser 03_Prologue o 02_Restaurant como respaldo.");

            SaveData freshSave = new SaveData
            {
                prologueCompleted = false,
                prologueStep = 0
            };
            Assert.AreEqual(0, PrologueController.ResolveResumeStep(freshSave, null),
                "Una partida nueva debe iniciar en el paso 0 del prologo (carta de Don Mateo).");

            string reason;
            bool canEnterWithoutCharacter = PrologueController.CanEnterRestaurant(
                freshSave, null, CharacterOutfit.ChefBlack, out reason);
            Assert.IsFalse(canEnterWithoutCharacter,
                "No debe permitir entrar al restaurante sin personaje seleccionado.");
            Assert.IsFalse(string.IsNullOrEmpty(reason));

            CharacterSO emptyChar = TrackAsset(ScriptableObject.CreateInstance<CharacterSO>());
            emptyChar.characterID = "test_empty";
            bool canEnterWithoutOutfit = PrologueController.CanEnterRestaurant(
                freshSave, emptyChar, CharacterOutfit.ChefBlack, out reason);
            Assert.IsFalse(canEnterWithoutOutfit,
                "No debe permitir entrar si el personaje no tiene el uniforme completo.");
        }

        [Test]
        public void TutorialManager_FullFiveStepProgression_AdvancesAndCompletesCleanly()
        {
            PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);

            GameObject saveGO = TrackGO(new GameObject("MockSave"));
            MockSaveManager saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData
            {
                hasStartedGame = true,
                prologueCompleted = true,
                tutorialCompleted = false,
                tutorialStep = 0
            };
            SetStatic(typeof(SaveManager), "instance", saveMgr);

            GameObject invGO = TrackGO(new GameObject("Inventory"));
            InventoryManager invMgr = invGO.AddComponent<InventoryManager>();
            SetStatic(typeof(InventoryManager), "Instance", invMgr);

            GameObject tutGO = TrackGO(new GameObject("TutorialManager"));
            TutorialManager tm = tutGO.AddComponent<TutorialManager>();
            InvokeLifecycle(tm, "Awake");
            InvokeLifecycle(tm, "Start");

            bool finishedEventFired = false;
            tm.OnTutorialFinished += () => finishedEventFired = true;

            Assert.IsTrue(tm.isTutorialActive);
            Assert.AreEqual(TutorialStep.HarvestFirstCrop, tm.currentStep);
            Assert.AreEqual(TutorialManager.HarvestPhoneShopMessage,
                TutorialManager.GetHarvestStepMessage(false));
            Assert.IsTrue(TutorialManager.ShouldAdvanceAfterPhonePurchase(
                TutorialStep.HarvestFirstCrop, true, false));

            // Paso 0 -> Paso 1: Compra en tienda del telefono
            bool added = invMgr.AddItem("ing_tomate", 1);
            Assert.IsTrue(added);
            GameEvents.TriggerPhoneShopDelivered("ing_tomate", 1);
            Assert.AreEqual(TutorialStep.CookFirstDish, tm.currentStep,
                "Paso 0 debe avanzar a CookFirstDish tras entrega de tienda del telefono.");

            // Paso 1 -> Paso 2: Iniciar coccion de un plato (outputIngredient == null)
            RecipeSO dishRecipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            dishRecipe.recipeID = "rec_test_dish";
            dishRecipe.outputIngredient = null;
            Assert.IsTrue(TutorialManager.ProducesDish(dishRecipe));
            GameEvents.TriggerCookingStarted(null, dishRecipe);
            Assert.AreEqual(TutorialStep.ServeCustomer, tm.currentStep,
                "Paso 1 debe avanzar a ServeCustomer al iniciar coccion de un plato.");

            // Paso 2 -> Paso 3: Servir y cobrar al cliente
            GameEvents.TriggerCustomerServed(null, true);
            Assert.AreEqual(TutorialStep.ExplainMarketAndFarming, tm.currentStep,
                "Paso 2 debe avanzar a ExplainMarketAndFarming tras servicio pagado.");

            // Paso 3 -> Paso 4: Boton Siguiente
            tm.NextStepFromButton();
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, tm.currentStep,
                "Paso 3 debe avanzar a ExplainQuestsAndFinish con Siguiente.");

            // Paso 4 -> Completed: Boton Finalizar
            tm.NextStepFromButton();
            Assert.AreEqual(TutorialStep.Completed, tm.currentStep);
            Assert.IsFalse(tm.isTutorialActive);
            Assert.IsTrue(finishedEventFired, "OnTutorialFinished debe dispararse al completar.");
            Assert.IsTrue(saveMgr.CurrentSave.tutorialCompleted,
                "SaveData.tutorialCompleted debe persistirse en true.");
        }

        [Test]
        public void TutorialUI_LargeTextAndRaycasts_KeepButtonsInteractableAndUnblocked()
        {
            UIFontHelper.SetLargeTextEnabled(true);

            GameObject canvasGO = TrackGO(new GameObject("TutorialCanvas",
                typeof(RectTransform), typeof(Canvas)));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RectTransform canvasRT = canvasGO.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(1280f, 720f);

            GameObject panelGO = new GameObject("TutorialPanel", typeof(RectTransform));
            panelGO.transform.SetParent(canvasRT, false);
            TutorialUI ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "Instance", ui);
            ui.EnsureVisualHierarchy();

            Assert.AreEqual(300, TutorialUI.TutorialSortingOrder);
            Assert.IsFalse(ui.panelBackground.raycastTarget);
            Assert.IsFalse(ui.innerParchment.raycastTarget);
            Assert.IsFalse(ui.avatarImage.raycastTarget);
            Assert.IsFalse(ui.speakerNameText.raycastTarget);
            Assert.IsFalse(ui.stepBadgeText.raycastTarget);
            Assert.IsFalse(ui.instructionText.raycastTarget);

            foreach (TutorialStep step in new[]
            {
                TutorialStep.HarvestFirstCrop,
                TutorialStep.CookFirstDish,
                TutorialStep.ServeCustomer,
                TutorialStep.ExplainMarketAndFarming,
                TutorialStep.ExplainQuestsAndFinish
            })
            {
                ui.ShowStep(step, "Instruccion de prueba con texto grande activado.");
                Assert.IsTrue(ui.panelRoot.activeSelf);
                Assert.IsTrue(ui.nextButton.gameObject.activeSelf);
                Assert.IsTrue(ui.nextButton.IsInteractable());
                Assert.IsTrue(ui.skipButton.gameObject.activeSelf);
                Assert.IsTrue(ui.skipButton.IsInteractable());
                Assert.IsTrue(ui.canvasGroup.blocksRaycasts);
                Assert.IsTrue(ui.tutorialRaycaster.enabled);
            }

            Assert.IsTrue(InventoryUI.IsBlockedByPhoneOrTutorial());
            ui.HideTutorialPanel();
            Assert.IsFalse(ui.panelRoot.activeSelf);
            Assert.IsFalse(ui.canvasGroup.blocksRaycasts);
            Assert.IsFalse(ui.tutorialRaycaster.enabled);
            Assert.IsFalse(InventoryUI.IsBlockedByPhoneOrTutorial(),
                "Al ocultar TutorialUI debe desbloquearse InventoryUI/Build/Storage.");
        }

        [Test]
        public void EscapeRouter_PriorityConsumesOncePerFrame()
        {
            EscapeRouter.ResetForTests();
            Assert.IsFalse(EscapeRouter.WasConsumedThisFrame);

            bool phoneConsumed = EscapeRouter.TryConsume(EscapePriority.Phone, true);
            Assert.IsTrue(phoneConsumed, "El telefono debe consumir Escape en el frame.");
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame);

            bool pauseConsumedSameFrame = EscapeRouter.TryConsume(EscapePriority.Pause, true);
            Assert.IsFalse(pauseConsumedSameFrame,
                "La pausa no debe consumir Escape en el mismo frame en que otro modal lo consumio.");

            EscapeRouter.ResetForTests();
            bool pauseConsumedClean = EscapeRouter.TryConsume(EscapePriority.Pause, true);
            Assert.IsTrue(pauseConsumedClean,
                "Sin modales superiores ni consumo previo, la pausa debe consumir Escape.");
        }

        [Test]
        public void FoodMotionAnimator_SteamPool_TogglesWithoutErrors()
        {
            GameObject dishGO = TrackGO(new GameObject("TestDish", typeof(SpriteRenderer)));
            FoodMotionAnimator animator = dishGO.AddComponent<FoodMotionAnimator>();
            InvokeLifecycle(animator, "Awake");

            Assert.DoesNotThrow(() =>
            {
                animator.SetupSteam(true);
                animator.SetupSteam(false);
                animator.SetupSteam(true);
                animator.SetupSteam(false);
            });
        }
    }
}
#endif
