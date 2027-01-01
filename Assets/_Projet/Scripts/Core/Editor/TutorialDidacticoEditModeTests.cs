#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_TUTORIAL_DIDACTICO")]
    public class TutorialDidacticoEditModeTests
    {
        private GameObject go;
        private TutorialManager tm;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("TM_Test");
            tm = go.AddComponent<TutorialManager>();
            // Forzar estado activo en paso de acción sin depender de SaveManager.
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.Moverse;
            tm.ResetStepTimerForCurrentStep();
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        private static void SetPrivateField(object obj, string name, object value)
        {
            var f = obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f, "Campo no encontrado: " + name);
            f.SetValue(obj, value);
        }

        private static T GetPrivateField<T>(object obj, string name)
        {
            var f = obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f, "Campo no encontrado: " + name);
            return (T)f.GetValue(obj);
        }

        [Test]
        public void Hints_PorPaso_ExistenParaPasosDeAccion()
        {
            TutorialStep[] pasos = new TutorialStep[]
            {
                TutorialStep.Moverse, TutorialStep.AbrirRestaurante, TutorialStep.TomarPedido,
                TutorialStep.CookFirstDish, TutorialStep.RetirarPlato, TutorialStep.ServeCustomer,
                TutorialStep.CobrarCuenta, TutorialStep.ComprarIngredientes
            };
            for (int i = 0; i < pasos.Length; i++)
            {
                string hint = tm.GetHintForStep(pasos[i]);
                string path = tm.GetStepByStepForStep(pasos[i]);
                Assert.IsFalse(string.IsNullOrWhiteSpace(hint), "Falta pista para " + pasos[i]);
                Assert.IsFalse(string.IsNullOrWhiteSpace(path), "Falta paso a paso para " + pasos[i]);
            }
        }

        [Test]
        public void Timer_AlResetear_QuedaSinAyuda()
        {
            tm.ResetStepTimerForCurrentStep();
            Assert.AreEqual(0, tm.CurrentHintLevel);
            Assert.IsFalse(tm.HelpAvailable);
        }

        [Test]
        public void HelpAvailable_SoloEnPasoActivoYOfrecido()
        {
            tm.currentStep = TutorialStep.CookFirstDish;
            tm.isTutorialActive = true;
            SetPrivateField(tm, "helpOffered", true);
            SetPrivateField(tm, "hintLevel", 2);
            Assert.IsTrue(tm.HelpAvailable);

            tm.currentStep = TutorialStep.Bienvenida;
            Assert.IsFalse(tm.HelpAvailable);

            tm.currentStep = TutorialStep.ExplainQuestsAndFinish;
            Assert.IsFalse(tm.HelpAvailable);
        }

        [Test]
        public void TryDoCurrentStepForPlayer_Moverse_AvanzaPaso()
        {
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.Moverse;
            tm.ResetStepTimerForCurrentStep();

            bool ok = tm.TryDoCurrentStepForPlayer();

            Assert.IsTrue(ok);
            Assert.AreEqual(TutorialStep.AbrirRestaurante, tm.currentStep);
        }

        [Test]
        public void HintLevel_SubeSegunTiempo()
        {
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.TomarPedido;
            tm.ResetStepTimerForCurrentStep();

            SetPrivateField(tm, "stepEnteredAtUnscaled", Time.unscaledTime - 13f);
            tm.RefreshHintLevel();
            Assert.AreEqual(1, tm.CurrentHintLevel);
            Assert.IsFalse(tm.HelpAvailable);

            SetPrivateField(tm, "stepEnteredAtUnscaled", Time.unscaledTime - 26f);
            tm.RefreshHintLevel();
            Assert.AreEqual(2, tm.CurrentHintLevel);
            Assert.IsFalse(tm.HelpAvailable);

            SetPrivateField(tm, "stepEnteredAtUnscaled", Time.unscaledTime - 46f);
            tm.RefreshHintLevel();
            Assert.AreEqual(2, tm.CurrentHintLevel);
            Assert.IsTrue(tm.HelpAvailable);
        }

        [Test]
        public void NoCambiaPartidasCompletadas_ConstantesSiguen()
        {
            Assert.AreEqual(2, TutorialManager.CurrentTutorialVersion);
            Assert.AreEqual(15000, TutorialManager.TutorialCompletionRewardCoins);
        }
    }
}
#endif
