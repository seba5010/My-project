using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Discovery;
using VillaDelChef.Managers;
using VillaDelChef.UI;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Arreglos de la partida del dueño del 2026-12-24: textos W, A, S, D, pausa de lectura del
    /// tutorial, frenesí bloqueado en el tutorial, sillas sin apilar, pistas de Elena ocultas,
    /// carteles de expansión fuera del comedor y sección Expansiones del teléfono.
    /// </summary>
    public class PartidaDuenoEditModeTests
    {
        private readonly List<Object> created = new List<Object>();
        private object previousTutorialInstance;
        private object previousTutorialUIInstance;

        private static readonly FieldInfo TutorialInstanceField =
            typeof(TutorialManager).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly PropertyInfo TutorialUIInstanceProp =
            typeof(TutorialUI).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);

        [SetUp]
        public void SetUp()
        {
            previousTutorialInstance = TutorialInstanceField.GetValue(null);
            previousTutorialUIInstance = TutorialUIInstanceProp.GetValue(null);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                TutorialInstanceField.SetValue(null, previousTutorialInstance);
                TutorialUIInstanceProp.SetValue(null, previousTutorialUIInstance);
                ExpansionSign.HideSignsInPlayMode = true;
                EntradaActual.Fija = null;
            }
            finally
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) Object.DestroyImmediate(created[i]);
                }
                created.Clear();
            }
        }

        private T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        private TutorialManager MakeTutorial(TutorialStep step)
        {
            var tm = Make<TutorialManager>("Tutorial");
            tm.currentStep = step;
            tm.isTutorialActive = true;
            TutorialInstanceField.SetValue(null, tm);
            return tm;
        }

        private TutorialUI MakeVisibleTutorialUI()
        {
            var ui = Make<TutorialUI>("TutorialUI");
            var panel = new GameObject("Panel");
            created.Add(panel);
            panel.transform.SetParent(ui.transform, false);
            ui.panelRoot = panel;
            TutorialUIInstanceProp.SetValue(null, ui);
            return ui;
        }

        [Test]
        public void TutorialTexts_SeparateMovementKeysWithCommas()
        {
            EntradaActual.Fija = TipoEntrada.Teclado;
            var tm = MakeTutorial(TutorialStep.Moverse);
            string move = tm.GetMessageForStep(TutorialStep.Moverse);
            string serve = tm.GetMessageForStep(TutorialStep.ServeCustomer);
            string cook = tm.GetMessageForStep(TutorialStep.CookFirstDish);
            StringAssert.Contains("W, A, S, D", move);
            StringAssert.DoesNotContain("WASD", move);
            StringAssert.DoesNotContain("WASD", serve);
            StringAssert.DoesNotContain("WASD", cook);
        }

        [Test]
        public void TutorialCard_PausesTimeUntilNext_AndDoesNotRepauseSameStep()
        {
            var tm = MakeTutorial(TutorialStep.Bienvenida);
            MakeVisibleTutorialUI();

            tm.TriggerCurrentStepMessage();
            Assert.IsTrue(TutorialManager.IsAwaitingAcknowledge, "El cartel de bienvenida debe esperar confirmación.");

            tm.NextStepFromButton();
            Assert.IsFalse(TutorialManager.IsAwaitingAcknowledge, "Siguiente reanuda el tiempo.");

            tm.TriggerCurrentStepMessage();
            Assert.IsFalse(TutorialManager.IsAwaitingAcknowledge, "El paso siguiente de acción no vuelve a pausar.");
        }

        [Test]
        public void TutorialPause_NeverAppliesWithoutVisibleCard()
        {
            var tm = MakeTutorial(TutorialStep.Bienvenida);
            TutorialUIInstanceProp.SetValue(null, null);
            tm.TriggerCurrentStepMessage();
            Assert.IsFalse(TutorialManager.IsAwaitingAcknowledge, "Sin cartel visible nunca se congela el juego.");
        }

        [Test]
        public void TutorialPause_ClearsWhenTutorialIsNotActive()
        {
            var tm = MakeTutorial(TutorialStep.Bienvenida);
            MakeVisibleTutorialUI();
            tm.TriggerCurrentStepMessage();
            Assert.IsTrue(TutorialManager.IsAwaitingAcknowledge);
            tm.isTutorialActive = false;
            Assert.IsFalse(TutorialManager.IsAwaitingAcknowledge);
            Assert.IsFalse(TutorialManager.IsTutorialInProgress);
        }

        [Test]
        public void Frenzy_IsBlockedWhileTutorialInProgress()
        {
            MakeTutorial(TutorialStep.Moverse);
            Assert.IsTrue(TutorialManager.IsTutorialInProgress);
            Assert.IsFalse(FrenzyManager.CanTriggerFrenzy, "Durante el tutorial no hay frenesí.");
        }

        [Test]
        public void DiningChairs_HaveAtMostOneChairPerSideColumn_NoStackedSideChairs()
        {
            var perTableSide = new Dictionary<string, int>();
            foreach (var chair in DiningLayoutPlan.Chairs)
            {
                if (chair.side != DiningLayoutPlan.ChairSide.West && chair.side != DiningLayoutPlan.ChairSide.East) continue;
                string key = chair.tableId + "_" + chair.side;
                perTableSide.TryGetValue(key, out int count);
                perTableSide[key] = count + 1;
            }
            foreach (var table in DiningLayoutPlan.Tables)
            {
                Assert.AreEqual(1, perTableSide.TryGetValue(table.id + "_West", out int w) ? w : 0, table.id + " oeste");
                Assert.AreEqual(1, perTableSide.TryGetValue(table.id + "_East", out int e) ? e : 0, table.id + " este");
            }
        }

        [Test]
        public void RestaurantRecipeClues_StayHiddenUntilElenaMission()
        {
            var specs = RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: false);
            bool foundTarro = false;
            foreach (var spec in specs)
            {
                if (spec.name == "Spot_Tarro_Despensa" || spec.name == "Spot_Atril_Comedor")
                {
                    Assert.AreEqual(RecipeDiscoveryWorldBootstrap.RestaurantCluesActivationQuestID, spec.activationQuestID, spec.name);
                    if (spec.name == "Spot_Tarro_Despensa") foundTarro = true;
                }
            }
            Assert.IsTrue(foundTarro);
        }

        [Test]
        public void ExpansionSign_HiddenForPhoneChannel_IsNotInteractable()
        {
            var go = new GameObject("Sign", typeof(BoxCollider2D), typeof(SpriteRenderer));
            created.Add(go);
            var sign = go.AddComponent<ExpansionSign>();
            Assert.IsTrue(sign.CanInteract);
            sign.HideForPhoneChannel();
            Assert.IsFalse(sign.CanInteract);
            Assert.IsFalse(go.GetComponent<SpriteRenderer>().enabled);
            Assert.IsFalse(go.GetComponent<BoxCollider2D>().enabled);
        }

        [Test]
        public void PhoneExpansionArt_UsesDedicatedSign()
        {
            var exp = ScriptableObject.CreateInstance<ExpansionSO>();
            created.Add(exp);
            exp.expansionID = "exp_crops";
            Sprite art = PhoneUIController.GetExpansionArt(exp);
            Assert.IsNotNull(art, "El huerto debe mostrar su cartel pixel art en la tarjeta del teléfono.");
        }
    }
}
