#if UNITY_EDITOR
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Network.Transport;
using VillaDelChef.NPC;
using VillaDelChef.UI;
using VillaDelChef.UI.MainMenu;
using Object = UnityEngine.Object;

namespace VillaDelChef.Core.Editor
{
    public sealed class MovilArreglos295EditModeTests
    {
        private System.Func<double> _relojAntes;
        private double _ahora;

        [SetUp]
        public void SetUp()
        {
            _relojAntes = EsperaServidor.Reloj;
            _ahora = 100d;
            EsperaServidor.Reloj = () => _ahora;
            EsperaServidor.Reiniciar();
        }

        [TearDown]
        public void TearDown()
        {
            EsperaServidor.Reloj = _relojAntes;
            EsperaServidor.Reiniciar();
        }

        [Test]
        public void Consola_SeApaga()
        {
            bool antes = Debug.developerConsoleEnabled;
            try
            {
                ConsolaDesarrollo.Apagar();
                Assert.IsFalse(Debug.developerConsoleVisible);
            }
            finally { Debug.developerConsoleEnabled = antes; }
        }

        [Test]
        public void Captura_EnAndroidPasaRutaRelativa()
        {
            const string datos = "/storage/emulated/0/Android/data/x/files";
            Assert.AreEqual("qa/a.png", QaCaptura.RutaParaCaptura(datos + "/qa/a.png", datos, true));
            Assert.AreEqual("../cache/a.png",
                QaCaptura.RutaParaCaptura("/storage/emulated/0/Android/data/x/cache/a.png", datos, true));
            Assert.AreEqual("D:/qa/a.png", QaCaptura.RutaParaCaptura("D:/qa/a.png", datos, false));
            Assert.AreEqual("qa/a.png", QaCaptura.RutaParaCaptura("qa/a.png", datos, true));
        }

        [Test]
        public void Servidor_EsperaCadaVezMasYSePuedeForzar()
        {
            float[] esperas = { 30f, 60f, 120f, 300f, 600f, 600f };
            foreach (float espera in esperas)
            {
                EsperaServidor.Registrar(0);
                EsperaServidor.Registrar(0); // un pedido lanzado junto no cuenta doble
                Assert.IsFalse(EsperaServidor.PuedeIntentar);
                Assert.AreEqual(espera, EsperaServidor.FaltanSegundos, 0.001d);
                _ahora += espera;
                Assert.IsTrue(EsperaServidor.PuedeIntentar);
            }
            EsperaServidor.Registrar(502);
            EsperaServidor.Forzar();
            Assert.IsTrue(EsperaServidor.PuedeIntentar);
            EsperaServidor.Registrar(404); // respondió: el servidor está
            Assert.AreEqual(0, EsperaServidor.Fallos);
        }

        [Test]
        public void Servidor_PlazoDePantalla()
        {
            Assert.LessOrEqual(EsperaServidor.PlazoPantallaMs, 8000);
            Assert.IsTrue(EsperaServidor.EnPlazo(Task.CompletedTask).Result);
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2147f, 966f)]
        [TestCase(1663f, 1247f)]
        public void Menu_PanelCabeEntreElTituloYElBorde(float ancho, float alto)
        {
            var panel = new Vector2(380f, 330f);
            float escala = MainMenuVisualController.EscalaMenu(new Vector2(ancho, alto), panel);
            float centro = MainMenuVisualController.PosicionMenu(alto, panel.y, 0.5f, escala);
            Assert.Greater(escala, 1.2f, "Los botones se ven más grandes que antes.");
            Assert.LessOrEqual(centro + panel.y * escala * 0.5f, alto * 0.5f - alto * 0.43f);
            Assert.GreaterOrEqual(centro - panel.y * escala * 0.5f, -alto * 0.5f + 74f, "Deja libre la cinta.");
        }

        [Test]
        public void Menu_CompactaSoloLosBotonesVisibles()
        {
            var panel = new GameObject("Panel", typeof(RectTransform));
            try
            {
                var rt = panel.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(380f, 440f);
                float[] alturas = { 130f, 65f, 0f, -60f, -120f };
                RectTransform primero = null, ultimo = null;
                for (int i = 0; i < alturas.Length; i++)
                {
                    var b = new GameObject("B" + i, typeof(RectTransform), typeof(Button)).GetComponent<RectTransform>();
                    b.SetParent(rt, false);
                    b.sizeDelta = new Vector2(310f, 50f);
                    b.anchoredPosition = new Vector2(0f, alturas[i]);
                    if (i == 4) b.gameObject.SetActive(false);
                    if (i == 0) primero = b;
                    if (i == 3) ultimo = b;
                }
                MainMenuVisualController.CompactarPanel(rt);
                MainMenuVisualController.CompactarPanel(rt);
                Assert.AreEqual(-ultimo.anchoredPosition.y, primero.anchoredPosition.y, 0.001f);
                Assert.AreEqual(308f, rt.sizeDelta.y, 0.001f);
            }
            finally { Object.DestroyImmediate(panel); }
        }

        [Test]
        public void Comandas_SeCorrenAlAreaSegura()
        {
            Assert.AreEqual(0f, TableOrderNotesUI.MargenSeguroDerecho(1920f, 1920f, 1f));
            Assert.AreEqual(0f, TableOrderNotesUI.MargenSeguroDerecho(1800f, 1920f, 1f));
            Assert.AreEqual(50f, TableOrderNotesUI.MargenSeguroDerecho(2400f, 2300f, 2f), 0.001f);
        }

        [Test]
        public void Coletos_EnElTutorialSeExplicaLaPalabra()
        {
            string ciudad = string.Join(" ", TutorialNivel5.Textos(TutorialNivel5.Cual.Ciudad, false));
            StringAssert.Contains("los colectivos negros, que acá les decimos coletos", ciudad);
        }

        [Test]
        public void Vendedor_SinRutaSeGuardaDeNocheSinAvisos()
        {
            var go = new GameObject("Vendedor", typeof(VendorBuilding), typeof(VendorScheduleController));
            var npc = new GameObject("Npc", typeof(NPCController));
            go.GetComponent<VendorBuilding>().associatedNPC = npc.GetComponent<NPCController>();
            try
            {
                var horario = go.GetComponent<VendorScheduleController>();
                const System.Reflection.BindingFlags privados = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(VendorScheduleController).GetField("initialized", privados).SetValue(horario, true);
                typeof(VendorScheduleController).GetMethod("ClockTick", privados).Invoke(horario, new object[] { 23, 0, "night" });
                Assert.AreEqual(VendorScheduleController.ScheduleState.AtHome, horario.State);
                Assert.IsFalse(npc.activeSelf);
                UnityEngine.TestTools.LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Object.DestroyImmediate(npc);
                Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
