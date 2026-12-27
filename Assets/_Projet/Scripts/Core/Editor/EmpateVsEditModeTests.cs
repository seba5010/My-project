#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.EditorTests;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class EmpateVsEditModeTests
    {
        private GameObject _go;
        private ChefVsChefController _vs;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("EmpateVsEditModeTests");
            _vs = _go.AddComponent<ChefVsChefController>();
            _vs.Initialize(_ => { });
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        [TestCase(100, 100, ResultadoAsalto.Empate)]
        [TestCase(100, 95, ResultadoAsalto.Empate)]
        [TestCase(95, 100, ResultadoAsalto.Empate)]
        [TestCase(100, 94, ResultadoAsalto.GanaLocal)]
        [TestCase(94, 100, ResultadoAsalto.GanaRival)]
        [TestCase(150, 143, ResultadoAsalto.Empate)]
        [TestCase(150, 142, ResultadoAsalto.GanaLocal)]
        [TestCase(0, 0, ResultadoAsalto.Empate)]
        [TestCase(1, 0, ResultadoAsalto.GanaLocal)]
        [TestCase(0, 1, ResultadoAsalto.GanaRival)]
        public void PeleaLogica_ReglaEmpate5PorCientoYDobleCaida(int vidaLocal, int vidaRival, ResultadoAsalto esperado)
        {
            Assert.AreEqual(esperado, PeleaLogica.Resultado(vidaLocal, vidaRival));
        }

        [Test]
        public void PeleaLogica_Ronda4_UnPuntoDecide_YIgualPasaAGolpeDeOro()
        {
            Assert.AreEqual(ResultadoAsalto.GanaLocal, PeleaLogica.ResultadoRonda4(101, 100));
            Assert.AreEqual(ResultadoAsalto.GanaRival, PeleaLogica.ResultadoRonda4(100, 101));
            Assert.AreEqual(ResultadoAsalto.Empate, PeleaLogica.ResultadoRonda4(100, 100));
            Assert.AreEqual(ResultadoAsalto.Empate, PeleaLogica.ResultadoRonda4(0, 0));
        }

        [Test]
        public void ModoCompleto_EmpateEnRonda3_HabilitaEmpateDePartida()
        {
            _vs.Modo = ModoVs.Completo;
            _vs.StartMatch();
            JugarRonda(5000, 1000);
            _vs.SiguienteRonda();
            JugarRonda(1000, 5000);

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.IsTrue(_vs.HayDesempate);
            _vs.ResolverResultadoFinal(PeleaLogica.Resultado(100, 95));
            Assert.IsTrue(_vs.HayEmpateDePartida);
            Assert.AreEqual("Empate", _vs.WinnerId);
        }

        [Test]
        public void ModoSoloConecta3_Margen5PorCientoEnTotales_EmpataYDerivaSemillaRonda4()
        {
            Assert.AreEqual("Empate", DesempateVs.ResolverSoloConecta3(1, 1, 10000, 9500));
            Assert.AreEqual("Local", DesempateVs.ResolverSoloConecta3(1, 1, 10000, 9499));
            Assert.AreEqual("Opponent", DesempateVs.ResolverSoloConecta3(1, 1, 9499, 10000));

            int s1 = DesempateVs.SemillaRonda4(12345);
            int s2 = DesempateVs.SemillaRonda4(12345);
            Assert.AreEqual(s1, s2);
            Assert.AreNotEqual(12345, s1);
            Assert.AreNotEqual(0, DesempateVs.SemillaRonda4(0));
        }

        [Test]
        public void ModoSoloPelea_EmpateNoDaMarca_Maximo3Asaltos()
        {
            int local = 0, rival = 0;

            DesempateVs.SiguienteAsaltoPuraPelea(ref local, ref rival, ResultadoAsalto.Empate, 1, out bool fin1, out bool emp1);
            Assert.AreEqual((0, 0), (local, rival));
            Assert.IsFalse(fin1);
            Assert.IsFalse(emp1);

            DesempateVs.SiguienteAsaltoPuraPelea(ref local, ref rival, ResultadoAsalto.GanaLocal, 2, out bool fin2, out bool emp2);
            Assert.AreEqual((1, 0), (local, rival));
            Assert.IsFalse(fin2);
            Assert.IsFalse(emp2);

            DesempateVs.SiguienteAsaltoPuraPelea(ref local, ref rival, ResultadoAsalto.GanaRival, 3, out bool fin3, out bool emp3);
            Assert.AreEqual((1, 1), (local, rival));
            Assert.IsTrue(fin3);
            Assert.IsTrue(emp3);
        }

        [Test]
        public void Votacion_DosDesempate_JuegaRonda4_YUnoEmpate_QuedaEmpate()
        {
            var v = new DesempateVs.Votacion();
            Assert.IsFalse(v.VotarLocal(2), "Fuera de momento se ignora");

            v.Iniciar();
            Assert.IsFalse(v.VotarLocal(99), "Valor inválido se ignora");
            Assert.IsFalse(v.RecibirVotoRival(0), "Valor inválido rival se ignora");

            Assert.IsTrue(v.VotarLocal((int)EleccionEmpate.Desempate));
            Assert.IsFalse(v.VotarLocal((int)EleccionEmpate.Empate), "No se puede cambiar tras votar");
            Assert.IsFalse(v.Resuelta);

            Assert.IsTrue(v.RecibirVotoRival((int)EleccionEmpate.Desempate));
            Assert.IsFalse(v.RecibirVotoRival((int)EleccionEmpate.Empate), "Voto repetido se ignora");
            Assert.AreEqual(ResolucionEmpate.JugarRonda4, v.Resolucion);

            var v2 = new DesempateVs.Votacion();
            v2.Iniciar();
            Assert.IsTrue(v2.VotarLocal((int)EleccionEmpate.Desempate));
            Assert.IsTrue(v2.RecibirVotoRival((int)EleccionEmpate.Empate));
            Assert.AreEqual(ResolucionEmpate.Empatados, v2.Resolucion);
        }

        [Test]
        public void Votacion_TiempoAgotadoLocalORival_ResuelveEmpate()
        {
            var vLocalTimeout = new DesempateVs.Votacion();
            vLocalTimeout.Iniciar();
            Assert.IsTrue(vLocalTimeout.AgotarTiempoLocal(out int choice));
            Assert.AreEqual(1, choice);
            Assert.AreEqual(ResolucionEmpate.Empatados, vLocalTimeout.Resolucion);

            var vRivalTimeout = new DesempateVs.Votacion();
            vRivalTimeout.Iniciar();
            Assert.IsTrue(vRivalTimeout.VotarLocal(2));
            Assert.IsTrue(vRivalTimeout.AgotarEsperaRival());
            Assert.AreEqual(ResolucionEmpate.Empatados, vRivalTimeout.Resolucion);
        }

        [Test]
        public void Votacion_VotoTemprano_SeGuardaSoloElPrimeroYSeLimpiaEntrePartidas()
        {
            var v = new DesempateVs.Votacion();
            Assert.IsFalse(v.RecibirVotoRival(99), "Voto inválido temprano se ignora");
            Assert.IsTrue(v.RecibirVotoRival((int)EleccionEmpate.Desempate), "Primer voto válido temprano se guarda");
            Assert.IsFalse(v.RecibirVotoRival((int)EleccionEmpate.Empate), "Segundo voto temprano no pisa al primero");

            v.Iniciar();
            Assert.AreEqual(EleccionEmpate.Desempate, v.SuEleccion);
            Assert.IsFalse(v.Resuelta);
            Assert.IsTrue(v.VotarLocal((int)EleccionEmpate.Desempate));
            Assert.AreEqual(ResolucionEmpate.JugarRonda4, v.Resolucion);

            // Al limpiar para una nueva partida, un voto temprano previo no se arrastra.
            Assert.IsTrue(v.ForzarEmpatePorTimeout());
            Assert.AreEqual(ResolucionEmpate.Empatados, v.Resolucion);
            v.Limpiar();
            Assert.IsTrue(v.RecibirVotoRival((int)EleccionEmpate.Empate));
            v.Limpiar();
            v.Iniciar();
            Assert.AreEqual(EleccionEmpate.Ninguna, v.SuEleccion);
            Assert.AreEqual(ResolucionEmpate.Pendiente, v.Resolucion);
        }

        [Test]
        public void Protocolo_ChefVsChefTieVoteYPunchTie_SerializanCorrectamente()
        {
            var pVote = new NetworkPacket(NetworkPacketType.ChefVsChefTieVote, "Local", new ChefVsChefTieVotePayload { choice = 2 });
            Assert.AreEqual(15, (int)pVote.Type);
            Assert.AreEqual(2, pVote.GetPayload<ChefVsChefTieVotePayload>().choice);

            var pPunch = new NetworkPacket(NetworkPacketType.ChefVsChefPunch, "Local", new ChefVsChefPunchPayload { fight = 3, over = true, hostWins = false, tie = true });
            var u = pPunch.GetPayload<ChefVsChefPunchPayload>();
            Assert.IsTrue(u.over);
            Assert.IsTrue(u.tie);
            Assert.IsFalse(u.hostWins);
        }

        [Test]
        public void Apuesta_DevueltaUnaSolaVezEnEmpate()
        {
            var scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            var host = new GameObject("ApuestaEmpateTest");
            try
            {
                var save = host.AddComponent<KitchenTestSaveManager>();
                EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, save);
                var caja = host.AddComponent<EconomyManager>();
                EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, caja);
                caja.SettleDeferredIncome(100000 - caja.Coins);
                if (caja.Coins > 100000) caja.SpendCoins(caja.Coins - 100000);

                var bolsa = new BolsaApuesta();
                Assert.IsTrue(bolsa.Poner(10000));
                Assert.AreEqual(90000, caja.Coins);

                Assert.IsTrue(bolsa.Cerrar(FinApuesta.Devuelta, "Rival"));
                Assert.IsFalse(bolsa.Cerrar(FinApuesta.Ganada, "Rival"), "No se cierra dos veces");
                Assert.AreEqual(100000, caja.Coins);
            }
            finally
            {
                Object.DestroyImmediate(host);
                scope.Dispose();
            }
        }

        [Test]
        public void OnlineRelayTransport_MensajeFinalConDrawsYResultPorModo()
        {
            var msg = new OnlineRelayTransport.Mensaje
            {
                t = "result",
                mine = new[] { 2 },
                theirs = new[] { 2 },
                won = false,
                draw = true,
                mode = "pelea"
            };
            string json = JsonUtility.ToJson(msg);
            StringAssert.Contains("\"draw\":true", json);
            StringAssert.Contains("\"mode\":\"pelea\"", json);
            StringAssert.Contains("\"won\":false", json);

            var red = new OnlineRelayTransport();
            int wins = 0, losses = 0, draws = 0;
            red.RecordConEmpatesRecibido += (w, l, d) => { wins = w; losses = l; draws = d; };
            typeof(OnlineRelayTransport).GetMethod("Procesar", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(red, new object[] { "{\"t\":\"final\",\"wins\":4,\"losses\":2,\"draws\":3}" });
            Assert.AreEqual((4, 2, 3), (wins, losses, draws));
            red.Cerrar();
        }

        [Test]
        public void MusicaVs_ClipsDesempateYRespaldo_TienenNombresExactos()
        {
            Assert.AreEqual("metal_4", MusicaVs.ResolverCancionDesempate(true));
            Assert.AreEqual("entrada_31", MusicaVs.ResolverEntradaDesempate(true));
            Assert.AreEqual("metal_3", MusicaVs.ResolverCancionDesempate(false));
            Assert.AreEqual("entrada_33", MusicaVs.ResolverEntradaDesempate(false));
        }

        [Test]
        public void ArmarDetalleResultado_Completo_SinYConRonda4()
        {
            int[] mias = { 5000, 1000 };
            int[] suyas = { 1000, 5000 };

            string sinPelea = Junta3UI.ArmarDetalleResultado(
                ModoVs.Completo, "Camilo", "Elena",
                new[] { 5000, 4000 }, new[] { 1000, 2000 },
                2, 0, 0, 0,
                peleo: false, resultadoRonda3: null, jugoRonda4: false, empatePorAcuerdo: false, abandono: false, winnerId: "Local");
            Assert.AreEqual(2, sinPelea.Split('\n').Length);
            StringAssert.DoesNotContain("Ronda 3:", sinPelea);
            StringAssert.DoesNotContain("Ronda 4:", sinPelea);

            string ganoR3 = Junta3UI.ArmarDetalleResultado(
                ModoVs.Completo, "Camilo", "Elena", mias, suyas,
                1, 1, 0, 0,
                peleo: true, resultadoRonda3: ResultadoAsalto.GanaLocal, jugoRonda4: false, empatePorAcuerdo: false, abandono: false, winnerId: "Local");
            string[] lineasR3 = ganoR3.Split('\n');
            Assert.AreEqual(3, lineasR3.Length);
            StringAssert.StartsWith("Ronda 1:", lineasR3[0]);
            StringAssert.StartsWith("Ronda 2:", lineasR3[1]);
            Assert.AreEqual("Ronda 3: pelea, ganó Camilo", lineasR3[2]);

            string conR4 = Junta3UI.ArmarDetalleResultado(
                ModoVs.Completo, "Camilo", "Elena", mias, suyas,
                1, 1, 0, 0,
                peleo: true, resultadoRonda3: ResultadoAsalto.Empate, jugoRonda4: true, empatePorAcuerdo: false, abandono: false, winnerId: "Opponent");
            string[] lineasR4 = conR4.Split('\n');
            Assert.AreEqual(4, lineasR4.Length);
            StringAssert.StartsWith("Ronda 1:", lineasR4[0]);
            StringAssert.StartsWith("Ronda 2:", lineasR4[1]);
            Assert.AreEqual("Ronda 3: pelea, empate", lineasR4[2]);
            Assert.AreEqual("Ronda 4: desempate, ganó Elena", lineasR4[3]);
        }

        [Test]
        public void ArmarDetalleResultado_SoloConecta3_SinYConRonda4()
        {
            int[] mias = { 5000, 1000, 3000 };
            int[] suyas = { 1000, 5000, 3000 };

            string sinR4 = Junta3UI.ArmarDetalleResultado(
                ModoVs.SoloConecta3, "Camilo", "Elena", mias, suyas,
                1, 1, 0, 0,
                peleo: false, resultadoRonda3: null, jugoRonda4: false, empatePorAcuerdo: false, abandono: false, winnerId: "Local");
            string[] lineasSin = sinR4.Split('\n');
            Assert.AreEqual(4, lineasSin.Length);
            StringAssert.StartsWith("Ronda 1:", lineasSin[0]);
            StringAssert.StartsWith("Ronda 2:", lineasSin[1]);
            StringAssert.StartsWith("Ronda 3:", lineasSin[2]);
            Assert.AreEqual("Empate en rondas: ganó quien vendió más en total", lineasSin[3]);

            string conR4 = Junta3UI.ArmarDetalleResultado(
                ModoVs.SoloConecta3, "Camilo", "Elena", mias, suyas,
                1, 1, 0, 0,
                peleo: false, resultadoRonda3: null, jugoRonda4: true, empatePorAcuerdo: false, abandono: false, winnerId: "Local");
            string[] lineasCon = conR4.Split('\n');
            Assert.AreEqual(4, lineasCon.Length);
            StringAssert.StartsWith("Ronda 1:", lineasCon[0]);
            StringAssert.StartsWith("Ronda 2:", lineasCon[1]);
            StringAssert.StartsWith("Ronda 3:", lineasCon[2]);
            Assert.AreEqual("Ronda 4: desempate, ganó Camilo", lineasCon[3]);
        }

        [Test]
        public void ArmarDetalleResultado_SoloPelea_SinYConRonda4()
        {
            string sinR4 = Junta3UI.ArmarDetalleResultado(
                ModoVs.SoloPelea, "Camilo", "Elena", null, null,
                0, 0, 2, 1,
                peleo: true, resultadoRonda3: null, jugoRonda4: false, empatePorAcuerdo: false, abandono: false, winnerId: "Local");
            Assert.AreEqual("Asaltos: 2 a 1", sinR4);

            string conR4 = Junta3UI.ArmarDetalleResultado(
                ModoVs.SoloPelea, "Camilo", "Elena", null, null,
                0, 0, 1, 1,
                peleo: true, resultadoRonda3: null, jugoRonda4: true, empatePorAcuerdo: false, abandono: false, winnerId: "Opponent");
            string[] lineas = conR4.Split('\n');
            Assert.AreEqual(2, lineas.Length);
            Assert.AreEqual("Asaltos: 1 a 1", lineas[0]);
            Assert.AreEqual("Ronda 4: desempate, ganó Elena", lineas[1]);
        }

        private void JugarRonda(int mias, int suyas)
        {
            if (mias > 0) _vs.RecordLocalDishSale(mias, 0, 1f);
            _vs.ApplyOpponentScoreSync(new ChefVsChefPayload { round = _vs.Ronda, totalSalesCoins = suyas, isMatchOver = true });
        }
    }
}
#endif
