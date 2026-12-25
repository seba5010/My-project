using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;

namespace VillaDelChef.Core.Editor
{
    /// <summary>Chef VS Chef: tablero de juntar 3, cierre de la partida, pelea de desempate y mensajes de la sala.</summary>
    public class VsJunta3EditModeTests
    {
        private GameObject _go;
        private ChefVsChefController _vs;
        private List<NetworkPacket> _enviados;

        [SetUp]
        public void Preparar()
        {
            _go = new GameObject("VsJunta3EditModeTests");
            _vs = _go.AddComponent<ChefVsChefController>();
            _enviados = new List<NetworkPacket>();
            _vs.Initialize(_enviados.Add);
        }

        [TearDown]
        public void Limpiar() => Object.DestroyImmediate(_go);

        [Test]
        public void Tablero_EmpiezaSinTriosYConJugada()
        {
            for (int semilla = 1; semilla <= 200; semilla++)
            {
                var t = new Junta3Logica(semilla);
                Assert.IsTrue(t.BuscarJugada(out _, out _), $"Semilla {semilla} sin jugadas");
                Assert.AreEqual(0, t.Quitar().Count, $"Semilla {semilla} empieza con un trío hecho");
            }
        }

        [Test]
        public void Tablero_MismaSemillaYJugadas_QuedaIgualEnLosDosEquipos()
        {
            var a = new Junta3Logica(2026);
            var b = new Junta3Logica(2026);
            for (int i = 0; i < 60; i++)
            {
                var jugadas = a.Jugadas();
                var jugada = jugadas[i % jugadas.Count];
                Resolver(a, jugada.Key, jugada.Value);
                Resolver(b, jugada.Key, jugada.Value);
                for (int x = 0; x < Junta3Logica.Lado; x++)
                    for (int y = 0; y < Junta3Logica.Lado; y++)
                    {
                        Assert.That(a[x, y], Is.InRange(0, Junta3Logica.Tipos - 1), "Quedó un hueco");
                        Assert.AreEqual(a[x, y], b[x, y], $"Los tableros se separaron en la jugada {i}");
                    }
                Assert.IsTrue(a.BuscarJugada(out _, out _));
            }
        }

        [Test]
        public void Tablero_CambioQueNoJunta_NoMueveNada()
        {
            var t = new Junta3Logica(7);
            var lejos = new Junta3Logica.Celda(6, 6);
            var origen = new Junta3Logica.Celda(0, 0);
            int antes = t[origen];
            Assert.IsFalse(t.Intercambiar(origen, lejos), "No son vecinas");
            Assert.IsFalse(t.Intercambiar(origen, new Junta3Logica.Celda(-1, 0)), "Fuera del tablero");
            Assert.AreEqual(antes, t[origen]);
        }

        [Test]
        public void Pelea_CadaGolpeGanaAUnoYPierdeConOtro()
        {
            Assert.AreEqual(1, PeleaLogica.Comparar(GolpePelea.Rapido, GolpePelea.Fuerte));
            Assert.AreEqual(1, PeleaLogica.Comparar(GolpePelea.Fuerte, GolpePelea.Cubrirse));
            Assert.AreEqual(1, PeleaLogica.Comparar(GolpePelea.Cubrirse, GolpePelea.Rapido));
            foreach (GolpePelea a in System.Enum.GetValues(typeof(GolpePelea)))
                foreach (GolpePelea b in System.Enum.GetValues(typeof(GolpePelea)))
                    Assert.AreEqual(-PeleaLogica.Comparar(b, a), PeleaLogica.Comparar(a, b), $"{a} contra {b}");
        }

        [Test]
        public void Pelea_SiempreTermina_YLosDosEquiposVenAlMismoGanador()
        {
            for (int semilla = 0; semilla < 300; semilla++)
            {
                var azar = new System.Random(semilla);
                var anfitrion = new PeleaLogica();
                var invitado = new PeleaLogica();
                int ventasA = azar.Next(3) * 100, ventasB = azar.Next(3) * 100;
                while (!anfitrion.Terminada)
                {
                    var a = (GolpePelea)azar.Next(4);
                    var b = (GolpePelea)azar.Next(4);
                    anfitrion.Jugar(a, b);
                    invitado.Jugar(b, a);
                }
                Assert.IsTrue(invitado.Terminada);
                Assert.AreNotEqual(anfitrion.GanaLocal(ventasA, ventasB, semilla, true),
                    invitado.GanaLocal(ventasB, ventasA, semilla, false), $"Semilla {semilla}: dos ganadores o ninguno");
            }
        }

        [TestCase(1000, 1000, true)]
        [TestCase(1000, 950, true)]
        [TestCase(950, 1000, true)]
        [TestCase(1000, 949, false)]
        [TestCase(0, 0, true)]
        [TestCase(100, 0, false)]
        public void Empate_EsHastaCincoPorCientoDeDiferencia(int a, int b, bool esperado) =>
            Assert.AreEqual(esperado, ChefVsChefController.EsEmpate(a, b));

        [Test]
        public void Final_ElRivalQueSeDeclaraGanadorNoCambiaElResultado()
        {
            _vs.StartMatch();
            _vs.RecordLocalDishSale(5000, 0, 1f);
            _vs.ApplyOpponentScoreSync(new ChefVsChefPayload { totalSalesCoins = 1000, isMatchOver = true, winnerId = "Local" });

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.IsTrue(_vs.IsLocalWinner);
            Assert.IsFalse(_vs.HayDesempate);
            var final = _enviados[_enviados.Count - 1].GetPayload<ChefVsChefPayload>();
            Assert.IsTrue(final.isMatchOver, "También hay que mandarle al rival nuestra venta final");
            Assert.AreEqual(5000, final.totalSalesCoins);
        }

        [Test]
        public void Final_Parejo_SeDecideConLaPelea()
        {
            _vs.StartMatch();
            _vs.RecordLocalDishSale(1000, 0, 1f);
            _vs.ApplyOpponentScoreSync(new ChefVsChefPayload { totalSalesCoins = 980, isMatchOver = true });

            Assert.IsTrue(_vs.HayDesempate);
            _vs.ResolverDesempate(false);
            Assert.IsFalse(_vs.IsLocalWinner, "Vendió un poco más, pero perdió la pelea");
        }

        [Test]
        public void RivalSeVa_GanaQuienSigueYNoHayPelea()
        {
            _vs.StartMatch();
            _vs.OpponentLeft();
            Assert.IsTrue(_vs.IsLocalWinner);
            Assert.IsFalse(_vs.HayDesempate);
        }

        [Test]
        public void Sala_LosMensajesDelServidorLleganAlJuego()
        {
            var red = new OnlineRelayTransport();
            string codigo = null, modo = null, rival = null, fallo = null;
            NetworkPacket paquete = null;
            red.SalaCreada += c => codigo = c;
            red.Unido += (m, r) => { modo = m; rival = r; };
            red.PaqueteRecibido += p => paquete = p;
            red.Fallo += f => fallo = f;

            Procesar(red, "{\"t\":\"created\",\"code\":\"AB23CD\"}");
            Assert.AreEqual("AB23CD", codigo);
            Assert.IsFalse(red.HayRival);

            Procesar(red, "{\"t\":\"joined\",\"code\":\"AB23CD\",\"mode\":\"ChefVsChef\",\"peer\":\"Ana\"}");
            Assert.AreEqual("ChefVsChef", modo);
            Assert.AreEqual("Ana", rival);
            Assert.IsTrue(red.HayRival);

            var original = new NetworkPacket(NetworkPacketType.ChefVsChefSwap, "Local", new ChefVsChefSwapPayload { x1 = 1, y1 = 2, x2 = 1, y2 = 3 });
            Procesar(red, JsonUtility.ToJson(new OnlineRelayTransport.Mensaje { t = "pkt", d = JsonUtility.ToJson(original) }));
            Assert.AreEqual(NetworkPacketType.ChefVsChefSwap, paquete.Type);
            Assert.AreEqual(3, paquete.GetPayload<ChefVsChefSwapPayload>().y2);

            Procesar(red, "{\"t\":\"error\",\"err\":\"sin_sala\",\"detail\":\"No existe esa sala.\"}");
            Assert.AreEqual("No existe esa sala.", fallo);
            Assert.DoesNotThrow(() => Procesar(red, "esto no es json"));
            red.Cerrar();
        }

        [Test]
        public void Servidor_DireccionYCodigoSeOrdenan()
        {
            Assert.AreEqual("AB23CD", OnlineRelayTransport.NormalizarCodigo(" ab2-3cd "));
            Assert.AreEqual("http://mi.server:8000", BackendConfig.Normalizar("mi.server:8000/"));
            Assert.AreEqual("", BackendConfig.Normalizar("ftp://algo"));
            StringAssert.StartsWith("wss://juego.cl/ws/match/?token=", BackendConfig.UrlPartidas("https://juego.cl", "x"));
        }

        private static void Resolver(Junta3Logica t, Junta3Logica.Celda a, Junta3Logica.Celda b)
        {
            Assert.IsTrue(t.Intercambiar(a, b));
            while (t.Quitar().Count > 0) t.Caer();
            t.MezclarSiHaceFalta();
        }

        private static void Procesar(OnlineRelayTransport red, string json) =>
            typeof(OnlineRelayTransport).GetMethod("Procesar", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(red, new object[] { json });
    }
}
