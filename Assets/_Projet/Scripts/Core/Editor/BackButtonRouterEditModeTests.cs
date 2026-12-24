#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode del enrutador de Atrás/Android: pila LIFO de paneles y
    /// señal para abrir pausa cuando no hay paneles que cerrar.
    /// </summary>
    [TestFixture]
    [Category("VDC_BOTON_ATRAS_ANDROID")]
    public class BackButtonRouterEditModeTests
    {
        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
        }

        [Test]
        public void LifoStack_ClosesTopPanelFirst()
        {
            string closed = string.Empty;
            object phone = new object();
            object inventory = new object();
            object dialog = new object();

            EscapeRouter.Register(phone, () => closed = "phone");
            EscapeRouter.Register(inventory, () => closed = "inventory");
            EscapeRouter.Register(dialog, () => closed = "dialog");

            Assert.AreEqual(3, EscapeRouter.BackStackCount);

            bool handled = EscapeRouter.HandleBackPress(true);

            Assert.IsTrue(handled, "Debe cerrar el panel superior.");
            Assert.AreEqual("dialog", closed, "Debe cerrar el último panel registrado (LIFO).");
            Assert.AreEqual(2, EscapeRouter.BackStackCount);
            Assert.AreSame(inventory, EscapeRouter.PeekBackStack());
        }

        [Test]
        public void LifoStack_ClosesInReverseOrder_OnePerPress()
        {
            System.Collections.Generic.List<string> closed = new System.Collections.Generic.List<string>();
            object a = new object();
            object b = new object();
            object c = new object();

            EscapeRouter.Register(a, () => closed.Add("A"));
            EscapeRouter.Register(b, () => closed.Add("B"));
            EscapeRouter.Register(c, () => closed.Add("C"));

            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "1ra pulsación: cierra C.");
            Assert.IsFalse(EscapeRouter.HandleBackPress(true), "Mismo frame: no debe cerrar otro panel.");

            // Siguiente frame/pulsación.
            typeof(EscapeRouter).GetField("consumedFrame", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(null, -1);
            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "2da pulsación: cierra B.");

            typeof(EscapeRouter).GetField("consumedFrame", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(null, -1);
            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "3ra pulsación: cierra A.");

            CollectionAssert.AreEqual(new[] { "C", "B", "A" }, closed);
            Assert.AreEqual(0, EscapeRouter.BackStackCount);
        }

        [Test]
        public void LifoStack_SequentialPresses_CloseOneByOne()
        {
            System.Collections.Generic.List<string> closed = new System.Collections.Generic.List<string>();
            object phone = new object();
            object build = new object();
            object missions = new object();

            EscapeRouter.Register(phone, () => closed.Add("phone"));
            EscapeRouter.Register(build, () => closed.Add("build"));
            EscapeRouter.Register(missions, () => closed.Add("missions"));

            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "1ra pulsación: cierra misiones.");
            // Simula siguiente frame.
            EscapeRouter.ResetForTests();
            EscapeRouter.Register(phone, () => closed.Add("phone"));
            EscapeRouter.Register(build, () => closed.Add("build"));

            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "2da pulsación: cierra construir.");
            EscapeRouter.ResetForTests();
            EscapeRouter.Register(phone, () => closed.Add("phone"));

            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "3ra pulsación: cierra teléfono.");

            CollectionAssert.AreEqual(new[] { "missions", "build", "phone" }, closed);
        }

        [Test]
        public void NoPanels_BackPressReturnsFalse_SoCallerCanTogglePause()
        {
            Assert.AreEqual(0, EscapeRouter.BackStackCount);

            bool handled = EscapeRouter.HandleBackPress(true);

            Assert.IsFalse(handled, "Sin paneles, el router no cierra nada y el llamador debe abrir/cerrar pausa.");
            Assert.IsFalse(EscapeRouter.WasConsumedThisFrame, "No debe consumir el frame cuando no hay panel que cerrar.");
        }

        [Test]
        public void BackPress_ConsumesFrame_OnlyOneClosePerPress()
        {
            int closeCount = 0;
            object a = new object();
            object b = new object();
            EscapeRouter.Register(a, () => closeCount++);
            EscapeRouter.Register(b, () => closeCount++);

            bool first = EscapeRouter.HandleBackPress(true);
            bool second = EscapeRouter.HandleBackPress(true);

            Assert.IsTrue(first);
            Assert.IsFalse(second, "La segunda llamada en el mismo frame no debe cerrar otro panel.");
            Assert.AreEqual(1, closeCount);
            Assert.AreEqual(1, EscapeRouter.BackStackCount, "Solo se cerró el panel superior.");
        }

        [Test]
        public void Register_MovesExistingOwnerToTop()
        {
            object a = new object();
            object b = new object();
            EscapeRouter.Register(a, () => { });
            EscapeRouter.Register(b, () => { });
            EscapeRouter.Register(a, () => { }); // re-registro: debe quedar arriba

            Assert.AreEqual(2, EscapeRouter.BackStackCount);
            Assert.AreSame(a, EscapeRouter.PeekBackStack());
        }

        [Test]
        public void Unregister_RemovesPanel_KeepingOrder()
        {
            string closed = string.Empty;
            object a = new object();
            object b = new object();
            object c = new object();
            EscapeRouter.Register(a, () => closed = "A");
            EscapeRouter.Register(b, () => closed = "B");
            EscapeRouter.Register(c, () => closed = "C");

            EscapeRouter.Unregister(b);
            EscapeRouter.HandleBackPress(true);

            Assert.AreEqual("C", closed);
            Assert.AreSame(a, EscapeRouter.PeekBackStack());
        }

        private sealed class DummyPanelBehaviour : UnityEngine.MonoBehaviour { }

        [Test]
        public void DestroyedMonoBehaviourOwner_IsPurged_AndDoesNotBlockPause()
        {
            var go = new UnityEngine.GameObject("DestroyedPanelTest");
            var panel = go.AddComponent<DummyPanelBehaviour>();
            bool invoked = false;

            EscapeRouter.Register(panel, () => invoked = true);
            Assert.AreEqual(1, EscapeRouter.BackStackCount);

            UnityEngine.Object.DestroyImmediate(go);

            Assert.IsNull(EscapeRouter.PeekBackStack(), "Un MonoBehaviour destruido no debe figurar como panel vivo.");
            bool handled = EscapeRouter.HandleBackPress(true);

            Assert.IsFalse(handled, "Un panel destruido no debe consumir Atrás ni bloquear la apertura de pausa.");
            Assert.IsFalse(invoked, "No debe invocar OnBack sobre un panel destruido.");
            Assert.IsFalse(EscapeRouter.WasConsumedThisFrame, "No debe consumir el frame tras purgar una referencia muerta.");
            Assert.AreEqual(0, EscapeRouter.BackStackCount);
        }
    }
}
#endif
