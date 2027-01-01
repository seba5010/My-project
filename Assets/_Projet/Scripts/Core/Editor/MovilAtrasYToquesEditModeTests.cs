#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>Atrás de Android en las ventanas de la revisión 285 y tamaños mínimos para el dedo.</summary>
    public class MovilAtrasYToquesEditModeTests
    {
        private readonly List<GameObject> _creados = new List<GameObject>();

        [SetUp]
        public void Preparar() => EscapeRouter.ResetForTests();

        [TearDown]
        public void Limpiar()
        {
            foreach (var go in _creados)
                if (go != null) Object.DestroyImmediate(go);
            _creados.Clear();
            EscapeRouter.ResetForTests();
        }

        private GameObject Nuevo(string nombre, params System.Type[] tipos)
        {
            var go = new GameObject(nombre, tipos);
            _creados.Add(go);
            return go;
        }

        private static void Poner(object dueno, string campo, object valor) =>
            dueno.GetType().GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dueno, valor);

        [Test]
        public void TomarAtras_SoloUnaVezPorCuadro()
        {
            Assert.IsFalse(UIInputFocusGuard.TomarAtras(false));
            Assert.IsTrue(UIInputFocusGuard.TomarAtras(true));
            Assert.IsFalse(UIInputFocusGuard.TomarAtras(true), "Atrás no puede cerrar dos ventanas en el mismo cuadro.");
        }

        [Test]
        public void Intercambio_AtrasLoCierra()
        {
            var ui = Nuevo("Trueque").AddComponent<RecipeTradingUI>();
            ui.panelRoot = Nuevo("Panel");

            Assert.IsTrue(ui.ProcesarAtras(true));
            Assert.IsFalse(ui.Abierto);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame);
        }

        [Test]
        public void MenuTaxi_AtrasLoCierra()
        {
            var paraderos = Nuevo("Paraderos").AddComponent<ParaderosCiudad>();
            var panel = Nuevo("MenuTaxi");
            Poner(paraderos, "_taxiMenuPanel", panel);
            Poner(paraderos, "_taxiMenuAbierto", true);

            Assert.IsTrue(paraderos.MenuTaxiAbierto);
            Assert.IsTrue(paraderos.ProcesarAtras(true));
            Assert.IsFalse(panel.activeSelf);
            Assert.IsFalse(paraderos.MenuTaxiAbierto);
        }

        [Test]
        public void MenuColectivo_AtrasLoCierra()
        {
            var trafico = Nuevo("Trafico").AddComponent<TraficoCiudad>();
            var panel = Nuevo("MenuColectivo");
            Poner(trafico, "_colectivoMenuPanel", panel);
            Poner(trafico, "_menuColectivoAbierto", true);

            Assert.IsTrue(trafico.ProcesarAtrasColectivo(true));
            Assert.IsFalse(panel.activeSelf);
            Assert.IsFalse(trafico.MenuColectivoAbierto);
        }

        [Test]
        public void Intercambio_BotonesDe48YZonaSegura()
        {
            var lienzo = Nuevo("Lienzo", typeof(Canvas));
            var host = Nuevo("Trueque", typeof(RectTransform));
            host.transform.SetParent(lienzo.transform, false);
            var ui = host.AddComponent<RecipeTradingUI>();
            ui.EnsureUIHierarchy();

            Assert.IsNotNull(host.GetComponent<SafeAreaFitter>());
            foreach (var boton in new[] { ui.closeButton, ui.confirmButton, ui.cancelButton })
                Assert.GreaterOrEqual(((RectTransform)boton.transform).sizeDelta.y, 48f, boton.name);
        }

        [Test]
        public void PanelCooperativo_BotonDe48YZonaSegura()
        {
            var lienzo = Nuevo("Lienzo", typeof(Canvas));
            var host = Nuevo("Coop", typeof(RectTransform));
            host.transform.SetParent(lienzo.transform, false);
            var ui = host.AddComponent<CoopSessionHUD>();
            ui.EnsureUIHierarchy();

            Assert.IsNotNull(host.GetComponent<SafeAreaFitter>());
            Assert.GreaterOrEqual(((RectTransform)ui.disconnectButton.transform).sizeDelta.y, 48f);
        }
    }
}
#endif
