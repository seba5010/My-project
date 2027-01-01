using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Multiplayer;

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
        public void MusicaDeSuspenso_CubreLosUltimos15SegundosYSuCampana()
        {
            var pista = UnityEngine.Resources.Load<UnityEngine.AudioClip>("Music/VS/ultimos_segundos");
            Assert.IsNotNull(pista);
            Assert.That(pista.length, Is.InRange(16f, 19f), "La campana cae en el segundo 15 y la ronda siguiente parte 5 s después");
        }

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
        public void Tablero_TambienSeMueveYSeJuntaEnDiagonal()
        {
            int movidas = 0, lineas = 0;
            for (int semilla = 1; semilla <= 60; semilla++)
            {
                var t = new Junta3Logica(semilla);
                foreach (var j in t.Jugadas())
                {
                    var prueba = new Junta3Logica(semilla);
                    Assert.IsTrue(prueba.Intercambiar(j.Key, j.Value));
                    var grupos = prueba.Quitar();
                    Assert.Greater(grupos.Count, 0, "Una jugada ofrecida tiene que vender algo");
                    if (j.Key.X != j.Value.X && j.Key.Y != j.Value.Y) movidas++;
                    foreach (var g in grupos)
                        if (g.Celdas.Count == 3 && g.Celdas.TrueForAll(c => g.Celdas.TrueForAll(o => o.Equals(c) || (o.X != c.X && o.Y != c.Y)))) lineas++;
                }
            }
            Assert.Greater(movidas, 0, "Nadie puede mover en diagonal");
            Assert.Greater(lineas, 0, "Nunca se junta una diagonal");
        }

        [Test]
        public void Tablero_LasCadenasNoSeHacenEternas()
        {
            int jugadas = 0, cadenas = 0;
            for (int semilla = 1; semilla <= 40; semilla++)
            {
                var t = new Junta3Logica(semilla);
                for (int i = 0; i < 25; i++, jugadas++)
                {
                    Assert.IsTrue(t.BuscarJugada(out var a, out var b) && t.Intercambiar(a, b));
                    while (t.Quitar().Count > 0) { t.Caer(); cadenas++; }
                    t.MezclarSiHaceFalta();
                }
            }
            Assert.Less(cadenas / (float)jugadas, 2.3f, "El tablero se juega solo");
        }

        [Test]
        public void Dedo_DistingueLasOchoDirecciones()
        {
            Assert.AreEqual(new Vector2Int(1, 0), VillaDelChef.UI.Multiplayer.Junta3Casilla.Rumbo(new Vector2(40f, 12f)));
            Assert.AreEqual(new Vector2Int(0, -1), VillaDelChef.UI.Multiplayer.Junta3Casilla.Rumbo(new Vector2(-10f, -40f)));
            Assert.AreEqual(new Vector2Int(1, 1), VillaDelChef.UI.Multiplayer.Junta3Casilla.Rumbo(new Vector2(30f, 34f)));
            Assert.AreEqual(new Vector2Int(-1, 1), VillaDelChef.UI.Multiplayer.Junta3Casilla.Rumbo(new Vector2(-30f, 20f)));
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

        private const float Cuadro = 1f / 60f;

        private static void Correr(Peleador a, Peleador b, float segundos, ControlPelea ca = default, ControlPelea cb = default)
        {
            for (float t = 0f; t < segundos; t += Cuadro)
            {
                a.Avanzar(Cuadro, ca, b.X);
                b.Avanzar(Cuadro, cb, a.X);
                if (a.Conecta(b, out var g)) b.Recibir(g, a.Mira);
                if (b.Conecta(a, out g)) a.Recibir(g, b.Mira);
                ca.Carrera = cb.Carrera = false;
                ca.Puno = ca.Patada = ca.Saltar = cb.Puno = cb.Patada = cb.Saltar = false;
            }
        }

        [Test]
        public void Pelea_ElPunoPegaDeCercaUnaVezYNoAlcanzaDeLejos()
        {
            var a = new Peleador { X = 0f };
            var b = new Peleador { X = 1.8f, Mira = -1 };
            Correr(a, b, 0.4f, new ControlPelea { Puno = true });
            Assert.AreEqual(Peleador.VidaMaxima - 5, b.Vida, "Cada puño descuenta una sola vez");
            var lejos = new Peleador { X = 5f, Mira = -1 };
            Correr(new Peleador { X = -2f }, lejos, 0.4f, new ControlPelea { Puno = true });
            Assert.AreEqual(Peleador.VidaMaxima, lejos.Vida);
        }

        [Test]
        public void Pelea_LaDefensaFrenaElGolpeYSeRompeSiSeAbusa()
        {
            var b = new Peleador { X = 1.8f, Mira = -1 };
            b.Avanzar(Cuadro, new ControlPelea { Defensa = true }, 0f);
            var patada = new GolpePelea { Dano = 9, Empuje = 6f, Aturde = 0.3f };
            Assert.AreEqual(ResultadoGolpe.Bloqueado, b.Recibir(patada, 1));
            Assert.AreEqual(Peleador.VidaMaxima - 1, b.Vida);
            ResultadoGolpe r = ResultadoGolpe.Bloqueado;
            for (int i = 0; i < 5 && r == ResultadoGolpe.Bloqueado; i++) r = b.Recibir(patada, 1);
            Assert.AreEqual(ResultadoGolpe.RompeGuardia, r);
            Assert.AreEqual(ResultadoGolpe.Golpe, b.Recibir(patada, 1), "Con la guardia rota el golpe entra completo");
        }

        [Test]
        public void Pelea_ElSaltoSubeCaeYNadieSaleDeLaArena()
        {
            var a = new Peleador { X = 0f };
            var b = new Peleador { X = 6f, Mira = -1 };
            Correr(a, b, 0.3f, new ControlPelea { Saltar = true });
            Assert.Greater(a.Y, 1f);
            Correr(a, b, 1f);
            Assert.AreEqual(0f, a.Y);
            Assert.AreEqual(EstadoPelea.Guardia, a.Estado);
            Correr(a, b, 5f, new ControlPelea { Mover = -1f }, new ControlPelea { Mover = 1f });
            Assert.AreEqual(-Peleador.Borde, a.X, 0.01f);
            Assert.AreEqual(Peleador.Borde, b.X, 0.01f);
        }

        [Test]
        public void Pelea_ElCaidoSeLevantaProtegidoYElNoqueadoNoSeLevanta()
        {
            var b = new Peleador { X = 0f, Mira = -1 };
            Assert.AreEqual(ResultadoGolpe.Derribo, b.Recibir(new GolpePelea { Dano = 10, Empuje = 5f, Derriba = true }, 1));
            for (float t = 0f; t < 1.2f; t += Cuadro) b.Avanzar(Cuadro, default, -3f);
            Assert.AreEqual(EstadoPelea.Guardia, b.Estado);
            Assert.IsTrue(b.Protegido);
            Assert.AreEqual(ResultadoGolpe.Nada, b.Recibir(new GolpePelea { Dano = 10 }, 1));
            for (float t = 0f; t < 1f; t += Cuadro) b.Avanzar(Cuadro, default, -3f);
            Assert.AreEqual(ResultadoGolpe.Nocaut, b.Recibir(new GolpePelea { Dano = 200, Empuje = 5f }, 1));
            for (float t = 0f; t < 4f; t += Cuadro) b.Avanzar(Cuadro, new ControlPelea { Saltar = true }, -3f);
            Assert.AreEqual(EstadoPelea.Caido, b.Estado);
        }

        [Test]
        public void Pelea_DosMaquinasTerminanLaMayoriaPorNocautYNingunaGanaSiempre()
        {
            int nocauts = 0, ganaA = 0;
            const int peleas = 60;
            for (int s = 0; s < peleas; s++)
            {
                var a = new Peleador { X = -3f };
                var b = new Peleador { X = 3f, Mira = -1 };
                var ia = new RivalPelea(s * 2 + 1);
                var ib = new RivalPelea(s * 2 + 2);
                float t = 0f;
                for (; t < PeleaLogica.Segundos && a.Vida > 0 && b.Vida > 0; t += Cuadro)
                {
                    a.Avanzar(Cuadro, ia.Decidir(Cuadro, a, b), b.X);
                    b.Avanzar(Cuadro, ib.Decidir(Cuadro, b, a), a.X);
                    if (a.Conecta(b, out var g)) b.Recibir(g, a.Mira);
                    if (b.Conecta(a, out g)) a.Recibir(g, b.Mira);
                }
                if (a.Vida == 0 || b.Vida == 0) nocauts++;
                if (a.Vida > b.Vida) ganaA++;
                Assert.Greater(t, 5f, "Una pelea no puede durar un suspiro");
            }
            Assert.Greater(nocauts, peleas / 2);
            Assert.That(ganaA, Is.InRange(peleas / 4, peleas * 3 / 4));
        }

        /// <summary>Aprieta cada golpe del combo apenas entra el anterior. P puño, K patada, g gancho, b barrida, S salto.</summary>
        private static int HacerCombo(string combo, Peleador a, Peleador b)
        {
            int va = 0, maximo = 0;
            var respondido = (EstadoPelea.Guardia, 0); // cada ataque se responde una sola vez
            for (float t = 0f; t < 2.5f; t += Cuadro)
            {
                bool aire = a.Estado == EstadoPelea.Salto && a.VelY < 8f;
                bool toca = va < combo.Length && (va == 0 || ((a.YaPego || aire) && respondido != (a.Estado, a.Cadena)));
                var c = new ControlPelea { Mover = 1f };
                if (toca)
                {
                    char g = combo[va++];
                    respondido = (a.Estado, a.Cadena);
                    c.Abajo = g == 'g' || g == 'b';
                    c.Puno = g == 'P' || g == 'g';
                    c.Patada = g == 'K' || g == 'b';
                    c.Saltar = g == 'S';
                }
                a.Avanzar(Cuadro, c, b.X);
                b.Avanzar(Cuadro, default, a.X);
                if (a.Conecta(b, out var golpe)) { b.Recibir(golpe, a.Mira); maximo = System.Math.Max(maximo, a.Combo); }
                if (va == combo.Length && a.Estado == EstadoPelea.Caminar) break;
            }
            return maximo;
        }

        [TestCase("PPP", 3, 18)]
        [TestCase("PPK", 3, 21)]
        [TestCase("Pb", 2, 12)]
        [TestCase("KgSK", 3, 25)]
        [TestCase("PPgSK", 4, 24)]
        public void Pelea_LosCombosEncadenan(string combo, int golpes, int dano)
        {
            var a = new Peleador { X = 0f };
            var b = new Peleador { X = 1.8f, Mira = -1 };
            Assert.AreEqual(golpes, HacerCombo(combo, a, b));
            Assert.AreEqual(dano, Peleador.VidaMaxima - b.Vida);
        }

        [Test]
        public void Pelea_AgacharseEsquivaElPunoPeroNoLaBarrida()
        {
            var a = new Peleador { X = 0f };
            var b = new Peleador { X = 1.8f, Mira = -1 };
            Correr(a, b, 0.2f, default, new ControlPelea { Abajo = true });
            Correr(a, b, 0.4f, new ControlPelea { Puno = true }, new ControlPelea { Abajo = true });
            Assert.AreEqual(Peleador.VidaMaxima, b.Vida);
            a.Avanzar(Cuadro, new ControlPelea { Patada = true, Abajo = true }, b.X);
            Correr(a, b, 0.4f, default, new ControlPelea { Abajo = true });
            Assert.AreEqual(Peleador.VidaMaxima - 7, b.Vida);
            Assert.IsTrue(b.Protegido || b.EnElAire, "La barrida bota");
        }

        [Test]
        public void Pelea_EnElAireSoloSePeganTresGolpes()
        {
            var b = new Peleador { X = 0f, Mira = -1 };
            var golpe = new GolpePelea { Dano = 5, Empuje = 1f, Derriba = true, Sube = 10f };
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(ResultadoGolpe.Derribo, b.Recibir(golpe, 1));
                b.Avanzar(Cuadro, default, -3f);
            }
            Assert.AreEqual(ResultadoGolpe.Nada, b.Recibir(golpe, 1));
        }

        [Test]
        public void Pelea_LaCarreraAvanzaMasQueCaminar()
        {
            var corre = new Peleador { X = -6f };
            var camina = new Peleador { X = -6f };
            Correr(corre, new Peleador { X = 6f }, 0.2f, new ControlPelea { Mover = 1f, Carrera = true });
            Correr(camina, new Peleador { X = 6f }, 0.2f, new ControlPelea { Mover = 1f });
            Assert.Greater(corre.X + 6f, (camina.X + 6f) * 2f);
        }

        [TestCase(CharacterOutfit.Normal, "normal")]
        [TestCase(CharacterOutfit.ChefWhite, "blanco")]
        [TestCase(CharacterOutfit.ChefBlack, "negro")]
        public void HojasDePelea_RespetanVestuario(CharacterOutfit traje, string sufijo)
        {
            var ruta = "Characters/Pelea/sebas_" + sufijo;
            Assert.AreEqual(ruta, HojaPelea.Ruta("sebas", traje));
            Assert.IsNotNull(Resources.Load<Texture2D>(ruta));
        }

        [Test]
        public void HojasDePelea_CumplenElFormato()
        {
            var hojas = Resources.LoadAll<Texture2D>("Characters/Pelea");
            Assert.IsNotEmpty(hojas);
            foreach (var hoja in hojas)
            {
                StringAssert.IsMatch("^[a-z_]+_(negro|blanco|normal)(_paso)?$", hoja.name);
                bool paso = hoja.name.EndsWith("_paso");
                Assert.AreEqual(paso ? 1920 : 1280, hoja.width, hoja.name);
                Assert.AreEqual(paso ? 320 : 1920, hoja.height, hoja.name);
                Assert.AreEqual(FilterMode.Point, hoja.filterMode, hoja.name);
                Assert.AreEqual(TextureFormat.RGBA32, hoja.format, hoja.name + " no debe comprimirse");
            }
        }

        [Test]
        public void Pelea_LosDosEquiposVenAlMismoGanador()
        {
            for (int semilla = 0; semilla < 40; semilla++)
                foreach (int vidaA in new[] { 0, 30 })
                    foreach (int vidaB in new[] { 0, 30 })
                        foreach (int ventasB in new[] { 100, 200 })
                            Assert.AreNotEqual(PeleaLogica.GanaLocal(vidaA, vidaB, 100, ventasB, semilla, true),
                                PeleaLogica.GanaLocal(vidaB, vidaA, ventasB, 100, semilla, false));
        }

        [TestCase(1000, 1000, true)]
        [TestCase(1000, 950, true)]
        [TestCase(950, 1000, true)]
        [TestCase(1000, 949, false)]
        [TestCase(0, 0, true)]
        [TestCase(100, 0, false)]
        public void Empate_EsHastaCincoPorCientoDeDiferencia(int a, int b, bool esperado) =>
            Assert.AreEqual(esperado, ChefVsChefController.EsEmpate(a, b));

        /// <summary>Juega una ronda completa con estas ventas.</summary>
        private void JugarRonda(int mias, int suyas)
        {
            if (_vs.State == ChefVsChefState.RoundEnded) _vs.SiguienteRonda();
            if (mias > 0) _vs.RecordLocalDishSale(mias, 0, 1f);
            _vs.ApplyOpponentScoreSync(new ChefVsChefPayload { round = _vs.Ronda, totalSalesCoins = suyas, isMatchOver = true, winnerId = "Local" });
        }

        [Test]
        public void Ronda_ElRivalQueSeDeclaraGanadorNoCambiaElResultado()
        {
            _vs.StartMatch();
            JugarRonda(5000, 1000);

            Assert.AreEqual(ChefVsChefState.RoundEnded, _vs.State);
            Assert.AreEqual((1, 0), (_vs.RondasLocal, _vs.RondasRival));
            var final = _enviados[_enviados.Count - 1].GetPayload<ChefVsChefPayload>();
            Assert.IsTrue(final.isMatchOver, "También hay que mandarle al rival nuestra venta final");
            Assert.AreEqual((1, 5000), (final.round, final.totalSalesCoins));
        }

        // La pelea es la tercera ronda y solo se juega si después de las dos primeras quedan iguales.
        [TestCase(5000, 1000, 4000, 1000, false, "Local")]
        [TestCase(1000, 5000, 1000, 4000, false, "Opponent")]
        [TestCase(9000, 1000, 1000, 4000, true, "Empate")]
        [TestCase(1000, 980, 700, 700, true, "Empate")]
        [TestCase(5000, 1000, 1000, 1010, false, "Local")]
        [TestCase(0, 0, 0, 0, true, "Empate")]
        public void Partida_DosRondasDeTableroYPeleaSoloSiQuedanIguales(int a1, int b1, int a2, int b2, bool pelea, string gana)
        {
            _vs.StartMatch();
            JugarRonda(a1, b1);
            Assert.IsFalse(_vs.HayDesempate, "No se pelea antes de la tercera ronda");
            Assert.IsTrue(_vs.EnPartida);
            JugarRonda(a2, b2);

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.AreEqual(pelea, _vs.HayDesempate);
            Assert.AreEqual(gana, _vs.WinnerId);
            CollectionAssert.AreEqual(new[] { a1, a2 }, _vs.VentasPorRondaLocal);
            CollectionAssert.AreEqual(new[] { b1, b2 }, _vs.VentasPorRondaRival);
            if (!pelea) return;
            _vs.ResolverDesempate(false);
            Assert.AreEqual("Opponent", _vs.WinnerId, "La pelea manda, sin importar quién vendió más");
        }

        [Test]
        public void Ronda_CadaUnaParteDeCeroEIgnoraMensajesDeOtra()
        {
            _vs.StartMatch();
            JugarRonda(5000, 1000);
            _vs.SiguienteRonda();

            Assert.AreEqual((2, 0, 0), (_vs.Ronda, _vs.LocalSalesCoins, _vs.OpponentSalesCoins));
            Assert.AreEqual(ChefVsChefController.MatchDuration, _vs.RemainingTime);
            _vs.ApplyOpponentScoreSync(new ChefVsChefPayload { round = 1, totalSalesCoins = 9999, isMatchOver = true });
            Assert.AreEqual(ChefVsChefState.InMatch, _vs.State, "Un aviso atrasado de la ronda 1 no cierra la 2");
            Assert.AreEqual(0, _vs.OpponentSalesCoins);
        }

        [Test]
        public void SoloConecta3_TerminaAntesSiAlguienGanaLasDosPrimeras()
        {
            _vs.Modo = ModoVs.SoloConecta3;
            _vs.StartMatch();
            JugarRonda(5000, 1000);
            Assert.AreEqual(ChefVsChefState.RoundEnded, _vs.State);
            JugarRonda(4000, 1000);

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.AreEqual(2, _vs.Ronda);
            Assert.AreEqual("Local", _vs.WinnerId);
            Assert.IsFalse(_vs.HayDesempate);
        }

        [Test]
        public void SoloConecta3_LlegaALaTerceraSiVanUnoAUno()
        {
            _vs.Modo = ModoVs.SoloConecta3;
            _vs.StartMatch();
            JugarRonda(5000, 1000);
            JugarRonda(1000, 5000);

            Assert.AreEqual(ChefVsChefState.RoundEnded, _vs.State);
            JugarRonda(3000, 1000);

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.AreEqual(3, _vs.Ronda);
            Assert.AreEqual((2, 1), (_vs.RondasLocal, _vs.RondasRival));
            Assert.AreEqual("Local", _vs.WinnerId);
            Assert.IsFalse(_vs.HayDesempate);
        }

        [Test]
        public void SoloConecta3_ConRondasIguales_GanaQuienVendioMas()
        {
            _vs.Modo = ModoVs.SoloConecta3;
            _vs.StartMatch();
            JugarRonda(9000, 1000);
            JugarRonda(1000, 4000);
            JugarRonda(2000, 2000);

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.AreEqual((1, 1), (_vs.RondasLocal, _vs.RondasRival));
            Assert.AreEqual("Local", _vs.WinnerId);
            Assert.IsFalse(_vs.HayDesempate);
        }

        [Test]
        public void SoloConecta3_ConTodoIgual_EsEmpateYSinPelea()
        {
            _vs.Modo = ModoVs.SoloConecta3;
            _vs.StartMatch();
            JugarRonda(3000, 1000);
            JugarRonda(1000, 3000);
            JugarRonda(2000, 2000);

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.AreEqual((1, 1), (_vs.RondasLocal, _vs.RondasRival));
            Assert.AreEqual("Empate", _vs.WinnerId);
            Assert.IsFalse(_vs.HayDesempate);
        }

        [Test]
        public void SoloPelea_ParteDirectoEnDesempate()
        {
            _vs.Modo = ModoVs.SoloPelea;
            Assert.AreEqual(0, _vs.TotalRondas);
            _vs.StartMatch();

            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.AreEqual("Empate", _vs.WinnerId);
            Assert.AreEqual(0f, _vs.RemainingTime);
            Assert.IsTrue(_vs.HayDesempate);

            _vs.ResolverDesempate(true);
            Assert.AreEqual("Local", _vs.WinnerId);
        }

        [Test]
        public void Frases_CadaChefTieneLasSuyasYCabenEnElGlobo()
        {
            foreach (string id in FrasesVs.ConVoz)
            {
                Assert.IsNotNull(Resources.Load<CharacterSO>("Characters/" + id), $"{id} no existe en el elenco");
                foreach (bool gana in new[] { true, false })
                {
                    var frases = FrasesVs.De(id, gana);
                    Assert.GreaterOrEqual(frases.Length, 3, id);
                    foreach (string f in frases)
                    {
                        Assert.LessOrEqual(f.Length, 72, f);
                        foreach (char c in f) Assert.Less((int)c, 0x2000, $"'{f}' trae un signo que la letra del juego no tiene");
                    }
                }
            }
            Assert.IsNotEmpty(FrasesVs.Elegir("sin_voz", true, -7), "quien no tiene voz propia usa las comunes");
            Assert.AreEqual(FrasesVs.Elegir("mario", false, 41), FrasesVs.Elegir("mario", false, 41));
        }

        [Test]
        public void StartViejoSinVsMode_SeLeeComoCompleto()
        {
            var payload = JsonUtility.FromJson<ChefVsChefStartPayload>("{\"seed\":12345,\"bet\":500}");
            Assert.AreEqual(12345, payload.seed);
            Assert.AreEqual(500, payload.bet);
            Assert.AreEqual(0, payload.vsMode);
            Assert.AreEqual(ModoVs.Completo, (ModoVs)payload.vsMode);
        }

        [Test]
        public void RivalSeVaEntreRondas_GanaQuienSigue()
        {
            _vs.StartMatch();
            JugarRonda(1000, 5000);
            _vs.OpponentLeft();
            Assert.AreEqual(ChefVsChefState.MatchEnded, _vs.State);
            Assert.IsTrue(_vs.IsLocalWinner);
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

            fallo = null;
            int ganadas = 0, perdidas = 0;
            red.RecordRecibido += (g, p) => { ganadas = g; perdidas = p; };
            Procesar(red, "{\"t\":\"final\",\"wins\":3,\"losses\":1}");
            Assert.AreEqual((3, 1), (ganadas, perdidas));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no coinciden"));
            Procesar(red, "{\"t\":\"error\",\"err\":\"resultado_distinto\",\"detail\":\"Los dos equipos no coinciden.\"}");
            Assert.IsNull(fallo, "Un resultado sin guardar no corta la partida");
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

        [Test]
        public void RestaurarChefs_DevuelveALosCostadosConEscalaYRotacionNormales()
        {
            var uiGo = new GameObject("Junta3UI_Test", typeof(RectTransform), typeof(Junta3UI));
            var yoGo = new GameObject("ChefYo_Test", typeof(RectTransform), typeof(Junta3Chef));
            var rivalGo = new GameObject("ChefRival_Test", typeof(RectTransform), typeof(Junta3Chef));
            try
            {
                var ui = uiGo.GetComponent<Junta3UI>();
                var yo = yoGo.GetComponent<Junta3Chef>();
                var rival = rivalGo.GetComponent<Junta3Chef>();
                const BindingFlags privados = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Junta3UI).GetField("_chefYo", privados).SetValue(ui, yo);
                typeof(Junta3UI).GetField("_chefRival", privados).SetValue(ui, rival);

                yo.Rect.anchoredPosition = new Vector2(-185f, -150f);
                yo.Rect.localScale = Vector3.one * 1.3f;
                yo.Rect.localRotation = Quaternion.Euler(0f, 0f, 15f);
                rival.Rect.anchoredPosition = new Vector2(185f, -150f);
                rival.Rect.localScale = new Vector3(-1.3f, 1.3f, 1.3f);
                rival.Rect.localRotation = Quaternion.Euler(0f, 0f, -15f);

                typeof(Junta3UI).GetMethod("RestaurarChefs", privados).Invoke(ui, null);

                Assert.AreEqual(new Vector2(-845f, -290f), yo.Rect.anchoredPosition);
                Assert.AreEqual(Vector3.one, yo.Rect.localScale);
                Assert.AreEqual(Quaternion.identity, yo.Rect.localRotation);
                Assert.AreEqual(new Vector2(845f, -330f), rival.Rect.anchoredPosition);
                Assert.AreEqual(Vector3.one, rival.Rect.localScale);
                Assert.AreEqual(Quaternion.identity, rival.Rect.localRotation);
            }
            finally
            {
                Object.DestroyImmediate(yoGo);
                Object.DestroyImmediate(rivalGo);
                Object.DestroyImmediate(uiGo);
            }
        }

        [Test]
        public void SoloPelea_TrasPreparar_MiMesaYMesaRivalNoEstanActivos()
        {
            _vs.Modo = ModoVs.SoloPelea;
            _vs.StartMatch();
            var uiGo = new GameObject("Junta3UI_SoloPelea_Test", typeof(RectTransform), typeof(Junta3UI));
            float tiempoAntes = Time.timeScale;
            bool segundoPlanoAntes = Application.runInBackground;
            try
            {
                var ui = uiGo.GetComponent<Junta3UI>();
                const BindingFlags privados = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Junta3UI).GetMethod("Preparar", privados).Invoke(ui, new object[] { _vs, 12345, true, new Junta3UI.Rival(), false, 0, null });

                var miMesa = uiGo.transform.Find("MiMesa");
                var mesaRival = uiGo.transform.Find("MesaRival");
                Assert.IsTrue(miMesa == null || !miMesa.gameObject.activeInHierarchy, "MiMesa no debe estar activa en SoloPelea");
                Assert.IsTrue(mesaRival == null || !mesaRival.gameObject.activeInHierarchy, "MesaRival no debe estar activa en SoloPelea");
            }
            finally
            {
                Time.timeScale = tiempoAntes;
                Application.runInBackground = segundoPlanoAntes;
                Object.DestroyImmediate(uiGo);
            }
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
