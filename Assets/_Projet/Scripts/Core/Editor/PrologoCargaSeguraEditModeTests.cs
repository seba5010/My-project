#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public class PrologoCargaSeguraEditModeTests
    {
        private const BindingFlags InstancePrivate = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;

        private static readonly FieldInfo CanLoadProbeField;
        private static readonly FieldInfo LoadAsyncProbeField;
        private static readonly FieldInfo IsTransitioningField;
        private static readonly MethodInfo FadeRoutineMethod;
        private static readonly FieldInfo IsEnteringRestaurantField;

        static PrologoCargaSeguraEditModeTests()
        {
            CanLoadProbeField = typeof(SceneAvailability).GetField("CanLoadForTests", StaticPrivate);
            Assert.IsNotNull(CanLoadProbeField, "SceneAvailability.CanLoadForTests field not found");
            LoadAsyncProbeField = typeof(PrologueVisualController).GetField("LoadSceneAsyncForTests", StaticPrivate);
            Assert.IsNotNull(LoadAsyncProbeField, "PrologueVisualController.LoadSceneAsyncForTests field not found");
            IsTransitioningField = typeof(PrologueVisualController).GetField("isTransitioning", InstancePrivate);
            Assert.IsNotNull(IsTransitioningField, "PrologueVisualController.isTransitioning field not found");
            FadeRoutineMethod = typeof(PrologueVisualController).GetMethod("FadeToBlackAndLoadRoutine", InstancePrivate);
            Assert.IsNotNull(FadeRoutineMethod, "PrologueVisualController.FadeToBlackAndLoadRoutine method not found");
            IsEnteringRestaurantField = typeof(PrologueController).GetField("isEnteringRestaurant", InstancePrivate);
            Assert.IsNotNull(IsEnteringRestaurantField, "PrologueController.isEnteringRestaurant field not found");
        }

        private object previousCanLoadProbe;
        private object previousLoadAsyncProbe;
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            previousCanLoadProbe = CanLoadProbeField.GetValue(null);
            previousLoadAsyncProbe = LoadAsyncProbeField.GetValue(null);
        }

        [TearDown]
        public void TearDown()
        {
            CanLoadProbeField.SetValue(null, previousCanLoadProbe);
            LoadAsyncProbeField.SetValue(null, previousLoadAsyncProbe);
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
        }

        private (PrologueVisualController visual, PrologueController controller, Image overlay, Button continueBtn) CreateHarness(bool activeHost = false)
        {
            var host = new GameObject("PrologoCargaSegura_Host");
            host.SetActive(activeHost); // En EditMode Awake/Start no corren.
            createdObjects.Add(host);

            var controller = host.AddComponent<PrologueController>();
            var visual = host.AddComponent<PrologueVisualController>();
            visual.prologueController = controller;
            visual.fadeDuration = 0f;

            var overlayGo = new GameObject("PrologueTransitionOverlay", typeof(RectTransform), typeof(Image));
            overlayGo.transform.SetParent(host.transform, false);
            var overlay = overlayGo.GetComponent<Image>();
            overlay.color = new Color(0.071f, 0.035f, 0.016f, 0f);
            overlayGo.SetActive(false);
            visual.transitionOverlay = overlay;

            var btnGo = new GameObject("EnterRestaurantBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(host.transform, false);
            var continueBtn = btnGo.GetComponent<Button>();
            controller.enterRestaurantBtn = continueBtn;

            return (visual, controller, overlay, continueBtn);
        }

        private static void RunRoutine(IEnumerator routine)
        {
            int guard = 0;
            while (routine.MoveNext())
            {
                guard++;
                if (guard > 64)
                {
                    Assert.Fail("La corrutina excedió el límite de iteraciones esperado en EditMode.");
                }
            }
        }

        [Test]
        public void EscenaDestinoDisponible_FundeANegroYCargaConLoadSceneAsync()
        {
            var (visual, _, overlay, _) = CreateHarness();
            string loadedScene = null;

            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "02_Restaurant"));
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(s =>
            {
                loadedScene = s;
                return new AsyncOperation();
            }));

            var routine = (IEnumerator)FadeRoutineMethod.Invoke(visual, new object[] { "02_Restaurant" });
            RunRoutine(routine);

            Assert.AreEqual("02_Restaurant", loadedScene);
            Assert.AreEqual(1f, overlay.color.a, 0.001f);
            Assert.IsTrue(overlay.gameObject.activeSelf);
        }

        [Test]
        public void EscenaDestinoAusente_UsaRespaldoRestauranteYRegistraWarning()
        {
            var (visual, _, _, _) = CreateHarness();
            string loadedScene = null;

            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "02_Restaurant"));
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(s =>
            {
                loadedScene = s;
                return new AsyncOperation();
            }));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("EscenaInexistente.*02_Restaurant"));
            var routine = (IEnumerator)FadeRoutineMethod.Invoke(visual, new object[] { "EscenaInexistente" });
            RunRoutine(routine);

            Assert.AreEqual("02_Restaurant", loadedScene);
        }

        [Test]
        public void RestauranteTambienAusente_UsaRespaldoMainMenu()
        {
            var (visual, _, _, _) = CreateHarness();
            string loadedScene = null;

            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "01_MainMenu"));
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(s =>
            {
                loadedScene = s;
                return new AsyncOperation();
            }));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("EscenaInexistente.*02_Restaurant"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("02_Restaurant.*01_MainMenu"));
            var routine = (IEnumerator)FadeRoutineMethod.Invoke(visual, new object[] { "EscenaInexistente" });
            RunRoutine(routine);

            Assert.AreEqual("01_MainMenu", loadedScene);
        }

        [Test]
        public void NingunaEscenaDisponible_RestauraOverlayTransparenteYBotonContinuar()
        {
            var (visual, controller, overlay, continueBtn) = CreateHarness();
            overlay.color = new Color(0f, 0f, 0f, 0.8f);
            overlay.gameObject.SetActive(true);
            continueBtn.interactable = false;
            continueBtn.gameObject.SetActive(false);
            IsEnteringRestaurantField.SetValue(controller, true);

            int loadCalls = 0;
            CanLoadProbeField.SetValue(null, new Func<string, bool>(_ => false));
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(_ =>
            {
                loadCalls++;
                return new AsyncOperation();
            }));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("EscenaInexistente.*02_Restaurant"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("02_Restaurant.*01_MainMenu"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Ninguna escena disponible"));

            var routine = (IEnumerator)FadeRoutineMethod.Invoke(visual, new object[] { "EscenaInexistente" });
            RunRoutine(routine);

            Assert.AreEqual(0, loadCalls);
            Assert.AreEqual(0f, overlay.color.a, 0.001f);
            Assert.IsFalse(overlay.gameObject.activeSelf);
            Assert.IsTrue(continueBtn.gameObject.activeSelf);
            Assert.IsTrue(continueBtn.interactable);
            Assert.IsFalse((bool)IsEnteringRestaurantField.GetValue(controller));
            Assert.IsFalse((bool)IsTransitioningField.GetValue(visual));
        }

        [Test]
        public void LoadSceneAsyncDevuelveNull_AplicaRespaldo_YSiTodosFallanRestauraUI()
        {
            var (visual, controller, overlay, continueBtn) = CreateHarness();
            var attempted = new List<string>();

            CanLoadProbeField.SetValue(null, new Func<string, bool>(_ => true));
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(s =>
            {
                attempted.Add(s);
                return s == "02_Restaurant" ? new AsyncOperation() : null;
            }));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("EscenaRota.*null"));
            var routineA = (IEnumerator)FadeRoutineMethod.Invoke(visual, new object[] { "EscenaRota" });
            RunRoutine(routineA);

            CollectionAssert.AreEqual(new[] { "EscenaRota", "02_Restaurant" }, attempted);

            // Caso B: todos devuelven null -> restaura overlay y botón para reintentar
            attempted.Clear();
            continueBtn.interactable = false;
            IsEnteringRestaurantField.SetValue(controller, true);
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(s =>
            {
                attempted.Add(s);
                return null;
            }));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("EscenaRota.*null"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("02_Restaurant.*null"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("01_MainMenu.*null"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Falló LoadSceneAsync"));

            var routineB = (IEnumerator)FadeRoutineMethod.Invoke(visual, new object[] { "EscenaRota" });
            RunRoutine(routineB);

            CollectionAssert.AreEqual(new[] { "EscenaRota", "02_Restaurant", "01_MainMenu" }, attempted);
            Assert.AreEqual(0f, overlay.color.a, 0.001f);
            Assert.IsFalse(overlay.gameObject.activeSelf);
            Assert.IsTrue(continueBtn.gameObject.activeSelf);
            Assert.IsTrue(continueBtn.interactable);
            Assert.IsFalse((bool)IsEnteringRestaurantField.GetValue(controller));
            Assert.IsFalse((bool)IsTransitioningField.GetValue(visual));
        }

        [Test]
        public void DoblePulsacionTransitionToScene_EvitaDobleEjecucion()
        {
            var (visual, _, _, _) = CreateHarness(activeHost: true);
            int loadCalls = 0;

            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "02_Restaurant"));
            LoadAsyncProbeField.SetValue(null, new Func<string, AsyncOperation>(_ =>
            {
                loadCalls++;
                return new AsyncOperation();
            }));

            visual.TransitionToScene("02_Restaurant");
            visual.TransitionToScene("02_Restaurant");

            Assert.IsTrue((bool)IsTransitioningField.GetValue(visual));
            Assert.AreEqual(1, loadCalls);
        }
    }
}
#endif
