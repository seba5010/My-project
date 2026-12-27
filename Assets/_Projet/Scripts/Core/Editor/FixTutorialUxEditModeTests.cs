#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Managers;
using VillaDelChef.UI;
using VillaDelChef.Core;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para FIX_TUTORIAL_UX (adaptadas al tutorial de 10 pasos):
    /// - TutorialManager avanza a ComprarIngredientes al cobrar a un cliente satisfecho en pasos de servicio.
    /// - Textos claros en ComprarIngredientes, RetirarPlato, ServeCustomer y CobrarCuenta.
    /// - Doble confirmación en el salto del prólogo (botón/mando/teclado) sin romper SkipIntro() directo.
    /// </summary>
    [Category("VDC_FIX_TUTORIAL_UX")]
    public class FixTutorialUxEditModeTests
    {
        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private TutorialManager previousTutorialManager;
        private PhoneUIController previousPhoneController;
        private bool previousSimulateMobile;

        [SetUp]
        public void SetUp()
        {
            previousTutorialManager = TutorialManager.Instance;
            previousPhoneController = PhoneUIController.Instance;
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            SetTutorialManagerInstance(null);
            SetStaticField(typeof(PhoneUIController), "active", null);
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
            SetTutorialManagerInstance(previousTutorialManager);
            SetStaticField(typeof(PhoneUIController), "active", previousPhoneController);
        }

        [Test]
        public void ShouldAdvanceAfterPaidService_OnlyWhenServiceStepActiveAndSatisfied()
        {
            Assert.IsTrue(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.CobrarCuenta, active: true, satisfied: true),
                "Un cliente satisfecho en paso de servicio debe avanzar el tutorial.");
            Assert.IsTrue(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.ServeCustomer, active: true, satisfied: true),
                "Un cliente satisfecho en ServeCustomer debe avanzar el tutorial.");

            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.CobrarCuenta, active: true, satisfied: false),
                "Un cliente no satisfecho no debe avanzar el tutorial (regla original).");
        }

        [Test]
        public void ShouldAdvanceAfterPaidService_DoesNotAdvance_WhenOutsideServiceStepsOrInactive()
        {
            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.Bienvenida, active: true, satisfied: true));
            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.Moverse, active: true, satisfied: true));
            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.ComprarIngredientes, active: true, satisfied: true));
            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.ExplainQuestsAndFinish, active: true, satisfied: true));
            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.CobrarCuenta, active: false, satisfied: true));
            Assert.IsFalse(
                TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.Completed, active: true, satisfied: true));
        }

        [Test]
        public void HandleCustomerServed_DoesNotAdvanceServiceStep_WhenUnsatisfied()
        {
            var tm = CreateTutorialManager();
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.CobrarCuenta;

            InvokePrivate(tm, "HandleCustomerServed", new object[] { null, false });

            Assert.AreEqual(TutorialStep.CobrarCuenta, tm.currentStep,
                "Un cliente no satisfecho no debe avanzar el paso de servicio.");
        }

        [Test]
        public void HandleCustomerServed_AdvancesToComprarIngredientes_WhenSatisfied()
        {
            var tm = CreateTutorialManager();
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.CobrarCuenta;

            InvokePrivate(tm, "HandleCustomerServed", new object[] { null, true });

            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep,
                "Un cliente satisfecho debe avanzar a ComprarIngredientes.");
        }

        [Test]
        public void ComprarIngredientesMessage_PointsToPhoneAndShopDirecto()
        {
            var tm = CreateTutorialManager();
            var phoneGo = TrackGO(new GameObject("Test_Phone_UX"));
            var phone = phoneGo.AddComponent<PhoneUIController>();
            SetStaticField(typeof(PhoneUIController), "active", phone);

            SetPrivateField(phone, "opened", false);
            string closedMsg = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            StringAssert.Contains("teléfono", closedMsg.ToLowerInvariant());

            SetPrivateField(phone, "opened", true);
            SetPrivateField(phone, "currentView", PhoneUIController.View.Inicio);
            string homeMsg = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            StringAssert.Contains("tienda", homeMsg.ToLowerInvariant());

            SetPrivateField(phone, "currentView", PhoneUIController.View.Tienda);
            string shopMsg = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            StringAssert.Contains("Directo", shopMsg);
            StringAssert.Contains("al instante", shopMsg);
        }

        [Test]
        public void ServeAndChargeMessages_ExplainServingAndBillingClearly()
        {
            var tm = CreateTutorialManager();
            tm.isTutorialActive = true;

            MobileTouchControlsUI.simulateMobileInEditor = true;
            string mobileServe = tm.GetMessageForStep(TutorialStep.ServeCustomer);
            string mobileBill = tm.GetMessageForStep(TutorialStep.CobrarCuenta);
            MobileTouchControlsUI.simulateMobileInEditor = false;
            string pcServe = tm.GetMessageForStep(TutorialStep.ServeCustomer);
            string pcBill = tm.GetMessageForStep(TutorialStep.CobrarCuenta);

            StringAssert.Contains("lleva el plato", mobileServe.ToLowerInvariant());
            StringAssert.Contains("servirle", mobileServe.ToLowerInvariant());
            StringAssert.Contains("lleva el plato", pcServe.ToLowerInvariant());
            StringAssert.Contains("servirle", pcServe.ToLowerInvariant());
            StringAssert.Contains("cuenta", mobileBill.ToLowerInvariant());
            StringAssert.Contains("cuenta", pcBill.ToLowerInvariant());
        }

        [Test]
        public void PrologueSkip_FirstPress_ArmsConfirmationAndChangesButtonText()
        {
            var controller = CreatePrologueController();
            InvokePrivate(controller, "EnsureEnhancedUIElements");
            InvokePrivate(controller, "ApplyCanonicalTexts");

            Assert.AreEqual("Saltar intro", GetSkipButtonText(controller));

            controller.OnSkipIntroPressed();

            Assert.IsTrue((bool)GetPrivateField(controller, "skipConfirmationArmed"),
                "El primer toque debe armar la confirmación.");
            Assert.AreEqual("¿Seguro?", GetSkipButtonText(controller),
                "El primer toque debe pedir confirmación.");
        }

        [Test]
        public void PrologueSkip_ExpiredConfirmation_RearmsInsteadOfSkipping()
        {
            var controller = CreatePrologueController();
            InvokePrivate(controller, "EnsureEnhancedUIElements");
            InvokePrivate(controller, "ApplyCanonicalTexts");

            controller.OnSkipIntroPressed();
            SetPrivateField(controller, "skipConfirmationDeadline", Time.unscaledTime - 1f);

            controller.OnSkipIntroPressed();

            Assert.IsTrue((bool)GetPrivateField(controller, "skipConfirmationArmed"),
                "Una confirmación expirada debe volver a armarse, no saltar.");
            Assert.AreEqual("¿Seguro?", GetSkipButtonText(controller));
        }

        [Test]
        public void PrologueSkip_ResetConfirmation_RestoresButtonLabel()
        {
            var controller = CreatePrologueController();
            InvokePrivate(controller, "EnsureEnhancedUIElements");
            InvokePrivate(controller, "ApplyCanonicalTexts");

            controller.OnSkipIntroPressed();
            InvokePrivate(controller, "ResetSkipConfirmation");

            Assert.IsFalse((bool)GetPrivateField(controller, "skipConfirmationArmed"));
            Assert.AreEqual("Saltar intro", GetSkipButtonText(controller));
        }

        [Test]
        public void PrologueSkip_DirectSkipIntro_DoesNotRequireConfirmation()
        {
            var controller = CreatePrologueController();
            InvokePrivate(controller, "EnsureEnhancedUIElements");
            InvokePrivate(controller, "ApplyCanonicalTexts");
            controller.OnSkipIntroPressed(); // arma confirmación

            // SkipIntro() directo debe seguir siendo salto directo (contrato para pruebas existentes).
            // En EditMode sin SaveManager, cae por el camino de error controlado y no debe lanzar excepción.
            LogAssert.Expect(LogType.Error, "[PrologueController] No se puede ingresar al restaurante: SaveData nulo.. Abortando ingreso.");
            Assert.DoesNotThrow(() => controller.SkipIntro());
            Assert.IsFalse((bool)GetPrivateField(controller, "skipConfirmationArmed"),
                "SkipIntro() directo debe limpiar el estado de confirmación.");
        }

        [Test]
        public void PrologueSkip_SecondPressWithinWindow_ExecutesSkipIntro()
        {
            var controller = CreatePrologueController();
            InvokePrivate(controller, "EnsureEnhancedUIElements");
            InvokePrivate(controller, "ApplyCanonicalTexts");

            controller.OnSkipIntroPressed(); // arma
            Assert.IsTrue((bool)GetPrivateField(controller, "skipConfirmationArmed"));

            // Segunda pulsación dentro de la ventana: debe ejecutar SkipIntro().
            // Sin SaveManager en EditMode el salto falla de forma controlada y re-habilita el botón;
            // eso prueba que se ejecutó SkipIntro() y no solo la confirmación.
            LogAssert.Expect(LogType.Error, "[PrologueController] No se puede ingresar al restaurante: SaveData nulo.. Abortando ingreso.");
            Assert.DoesNotThrow(() => controller.OnSkipIntroPressed());

            Assert.IsFalse((bool)GetPrivateField(controller, "skipConfirmationArmed"),
                "Tras ejecutar el salto, la confirmación debe quedar limpia.");
            Assert.AreEqual("Saltar intro", GetSkipButtonText(controller));
            var skipBtn = (UnityEngine.UI.Button)GetPrivateField(controller, "skipIntroBtn");
            Assert.IsTrue(skipBtn.interactable,
                "SkipIntro() se ejecutó (falló de forma controlada en EditMode y re-habilitó el botón).");
        }

        private TutorialManager CreateTutorialManager()
        {
            var go = TrackGO(new GameObject("Test_TutorialManager_FIX_TUTORIAL_UX"));
            var tm = go.AddComponent<TutorialManager>();
            SetTutorialManagerInstance(tm);
            return tm;
        }

        private PrologueController CreatePrologueController()
        {
            var go = TrackGO(new GameObject("Test_PrologueController_FIX_TUTORIAL_UX"));
            var controller = go.AddComponent<PrologueController>();
            return controller;
        }

        private static string GetSkipButtonText(PrologueController controller)
        {
            var btn = (UnityEngine.UI.Button)GetPrivateField(controller, "skipIntroBtn");
            return btn.GetComponentInChildren<UnityEngine.UI.Text>(true).text;
        }

        private GameObject TrackGO(GameObject go)
        {
            spawnedObjects.Add(go);
            return go;
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(method, $"No se encontró el método '{methodName}'.");
            method.Invoke(target, args);
        }

        private static void SetTutorialManagerInstance(TutorialManager instance)
        {
            typeof(TutorialManager)
                .GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?.SetValue(null, instance);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            field?.SetValue(null, value);
        }

        private static object GetPrivateField(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(field, $"No se encontró el campo '{fieldName}'.");
            return field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(field, $"No se encontró el campo '{fieldName}'.");
            field.SetValue(target, value);
        }
    }
}
#endif
