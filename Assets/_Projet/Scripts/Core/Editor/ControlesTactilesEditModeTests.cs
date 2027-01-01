using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class ControlesTactilesEditModeTests
    {
        private static readonly Vector2[] Pantallas =
        {
            new Vector2(1536f, 864f),  // 16:9
            new Vector2(1720f, 773f),  // 20:9
            new Vector2(1330f, 997f)   // 4:3
        };

        private bool _movilAntes;
        private readonly Dictionary<string, object> _prefs = new Dictionary<string, object>();
        private readonly List<GameObject> _creados = new List<GameObject>();

        [SetUp]
        public void Preparar()
        {
            _movilAntes = MobileTouchControlsUI.simulateMobileInEditor;
            Limpiar();
        }

        [TearDown]
        public void Terminar()
        {
            MisControlesUI.Cerrar(false);
            var menu = GameObject.Find("MisControles");
            if (menu != null) Object.DestroyImmediate(menu);
            foreach (var go in _creados) if (go != null) Object.DestroyImmediate(go);
            _creados.Clear();
            MobileTouchControlsUI.simulateMobileInEditor = _movilAntes;
            Limpiar();
        }

        private static void Limpiar()
        {
            DisposicionControles.Borrar();
            foreach (string clave in new[] { "TouchPad_PosX", "TouchPad_PosY", "TouchPad_Opacity", "TouchPad_IsFloating" }) PlayerPrefs.DeleteKey(clave);
        }

        [Test]
        public void Fraccion_IdaYVuelta_Y_Porcentaje()
        {
            foreach (Vector2 area in Pantallas)
            {
                var punto = new Vector2(area.x * 0.25f, area.y * 0.6f);
                Vector2 vuelta = DisposicionControles.Posicion(DisposicionControles.Fraccion(punto, area), area);
                Assert.AreEqual(punto.x, vuelta.x, 0.01f);
                Assert.AreEqual(punto.y, vuelta.y, 0.01f);
            }
            Assert.AreEqual(60, DisposicionControles.Porcentaje(DisposicionControles.EscalaMinima));
            Assert.AreEqual(200, DisposicionControles.Porcentaje(DisposicionControles.EscalaMaxima));
        }

        [Test]
        public void Fabrica_MasGrande_DentroDelArea_SinTaparse()
        {
            var ajustes = new Dictionary<IdControl, AjusteControl>();
            foreach (IdControl id in System.Enum.GetValues(typeof(IdControl))) ajustes[id] = DisposicionControles.DeFabrica(id);
            foreach (Vector2 area in Pantallas)
            {
                Assert.AreEqual(area.y * 0.27f, DisposicionControles.Resolver(IdControl.Joystick, ajustes[IdControl.Joystick], area).width, 0.5f);
                Assert.AreEqual(area.y * 0.18f, DisposicionControles.Resolver(IdControl.Accion, ajustes[IdControl.Accion], area).width, 0.5f);
                Assert.IsFalse(DisposicionControles.SeTapan(ajustes, DisposicionControles.DelRestaurante, area, out _, out _), area.ToString());
                var telefono = new Rect(area.x - 24f - PhoneUIController.TabWidth, PhoneUIController.TabBottom, PhoneUIController.TabWidth, PhoneUIController.TabHeight);
                foreach (IdControl id in DisposicionControles.DelRestaurante)
                    Assert.IsFalse(telefono.Overlaps(DisposicionControles.Resolver(id, ajustes[id], area)), $"{id} tapa el teléfono en {area}");
            }
            Assert.IsFalse(DisposicionControles.SeTapan(ajustes, DisposicionControles.DeLaPelea, new Vector2(1920f, 1080f), out _, out _));
        }

        [Test]
        public void Limites_NadaSaleDelArea()
        {
            foreach (Vector2 area in Pantallas)
                foreach (IdControl id in System.Enum.GetValues(typeof(IdControl)))
                    foreach (var fraccion in new[] { Vector2.zero, Vector2.one })
                    {
                        var ajuste = new AjusteControl { Movido = true, Fraccion = fraccion, Escala = 2f, Alfa = 1f };
                        Rect r = DisposicionControles.Resolver(id, ajuste, area);
                        Assert.GreaterOrEqual(r.xMin, 0f);
                        Assert.GreaterOrEqual(r.yMin, 0f);
                        Assert.LessOrEqual(r.xMax, area.x + 0.01f);
                        Assert.LessOrEqual(r.yMax, area.y + 0.01f);
                    }
        }

        [Test]
        public void Espejo_CambiaDeLado_Y_VuelveAFabrica()
        {
            foreach (Vector2 area in Pantallas)
                foreach (IdControl id in DisposicionControles.DelRestaurante)
                {
                    var zurdo = DisposicionControles.Espejo(id, DisposicionControles.DeFabrica(id), area);
                    Rect antes = DisposicionControles.Resolver(id, DisposicionControles.DeFabrica(id), area);
                    Rect despues = DisposicionControles.Resolver(id, zurdo, area);
                    Assert.AreEqual(area.x - antes.center.x, despues.center.x, 0.5f);
                    var telefono = new Rect(area.x - 24f - PhoneUIController.TabWidth, PhoneUIController.TabBottom, PhoneUIController.TabWidth, PhoneUIController.TabHeight);
                    Assert.IsFalse(telefono.Overlaps(despues), $"{id} zurdo tapa el teléfono en {area}");
                    Assert.IsFalse(DisposicionControles.Espejo(id, zurdo, area).Movido, $"{id} debe volver a fábrica en {area}");
                }
        }

        [Test]
        public void Solape_MasDeUnTercio()
        {
            var a = new Rect(0f, 0f, 90f, 90f);
            Assert.AreEqual(0f, DisposicionControles.Solape(a, new Rect(100f, 0f, 90f, 90f)));
            Assert.Less(DisposicionControles.Solape(a, new Rect(70f, 0f, 90f, 90f)), DisposicionControles.SolapeMaximo);
            Assert.Greater(DisposicionControles.Solape(a, new Rect(45f, 0f, 90f, 90f)), DisposicionControles.SolapeMaximo);
        }

        [Test]
        public void Migracion_ConservaElLugar_UnaSolaVez()
        {
            var area = Pantallas[1];
            PlayerPrefs.SetFloat("TouchPad_PosX", 400f);
            PlayerPrefs.SetFloat("TouchPad_PosY", 200f);
            PlayerPrefs.SetFloat("TouchPad_Opacity", 0.5f);
            DisposicionControles.Migrar(area);
            var joy = DisposicionControles.Leer(IdControl.Joystick);
            Assert.IsTrue(joy.Movido);
            Assert.AreEqual(464f, DisposicionControles.Resolver(IdControl.Joystick, joy, area).center.x, 0.5f);
            Assert.AreEqual(0.5f, DisposicionControles.Leer(IdControl.Accion).Alfa, 0.001f);

            PlayerPrefs.SetFloat("TouchPad_PosX", 900f);
            DisposicionControles.Migrar(area);
            Assert.AreEqual(joy.Fraccion.x, DisposicionControles.Leer(IdControl.Joystick).Fraccion.x, 0.0001f);
        }

        [Test]
        public void Menu_Cancelar_NoGuarda_Guardar_Guarda()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var menu = MisControlesUI.Abrir();
            Assert.IsNotNull(menu);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            menu.CambiarTamano(0.5f);
            MisControlesUI.Cerrar(false);
            Assert.AreEqual(1f, DisposicionControles.Leer(IdControl.Joystick).Escala, 0.001f);

            menu = MisControlesUI.Abrir();
            menu.CambiarTamano(0.5f);
            Assert.IsTrue(menu.PuedeGuardar);
            MisControlesUI.Cerrar(true);
            Assert.IsFalse(MisControlesUI.Abierta);
            Assert.AreEqual(1.5f, DisposicionControles.Leer(IdControl.Joystick).Escala, 0.001f);
        }

        [Test]
        public void Menu_ControlesEncima_NoDejaGuardar()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var menu = MisControlesUI.Abrir();
            Vector2 centro = menu.AreaDe(false) * 0.5f;
            menu.Mover(IdControl.Joystick, centro);
            menu.Mover(IdControl.Accion, centro);
            Assert.IsFalse(menu.PuedeGuardar);
            MisControlesUI.Cerrar(true);
            Assert.IsTrue(MisControlesUI.Abierta, "Con controles encima no se guarda ni se cierra.");
            Assert.IsFalse(DisposicionControles.Leer(IdControl.Joystick).Movido);
        }

        [Test]
        public void Joystick_RadioYPerilla_CrecenConElTamano()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var canvas = new GameObject("Canvas_Controles", typeof(RectTransform), typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = Pantallas[1];
            _creados.Add(canvas);
            var controles = MobileTouchControlsUI.EnsureInstalled(canvas.GetComponent<Canvas>());
            _creados.Add(controles.gameObject);
            controles.AplicarDisposicion();
            float normal = controles.joystickBase.sizeDelta.x;

            var ajuste = DisposicionControles.DeFabrica(IdControl.Joystick);
            ajuste.Escala = 1.5f;
            DisposicionControles.Guardar(IdControl.Joystick, ajuste);
            controles.LoadPreferences();

            Assert.AreEqual(normal * 1.5f, controles.joystickBase.sizeDelta.x, 0.5f);
            Assert.AreEqual(controles.joystickBase.sizeDelta.x * 0.5f, controles.joystickKnob.sizeDelta.x, 0.5f);
            Assert.AreEqual(controles.joystickBase.sizeDelta.x * 0.375f, controles.joystickRadius, 0.5f);
        }

        [Test]
        public void PC_NoCreaNada()
        {
            MobileTouchControlsUI.simulateMobileInEditor = false;
            Assert.IsNull(MisControlesUI.Abrir());
            Assert.IsFalse(MisControlesUI.Abierta);
            Assert.IsNull(GameObject.Find("MisControles"));
        }
    }
}
