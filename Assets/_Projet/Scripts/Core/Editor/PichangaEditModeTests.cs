#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Casino;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI.Casino;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CASINO")]
    public sealed class PichangaEditModeTests
    {
        private Scene _testScene;
        private string _tempDir;
        private SaveManager _saveMgr;
        private EconomyManager _ecoMgr;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("PichangaEditModeTests");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);

            _tempDir = Path.Combine(Path.GetTempPath(), "vdc_pichanga_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            CasinoLimites.UsarParaPruebas(new CasinoLimites(Path.Combine(_tempDir, "casino.json")));

            var saveGo = new GameObject("SaveManager_Test");
            SceneManager.MoveGameObjectToScene(saveGo, _testScene);
            _saveMgr = saveGo.AddComponent<SaveManager>();
            _saveMgr.CurrentSave = new SaveData { currentDay = 1, coins = 100000 };

            var ecoGo = new GameObject("EconomyManager_Test");
            SceneManager.MoveGameObjectToScene(ecoGo, _testScene);
            _ecoMgr = ecoGo.AddComponent<EconomyManager>();
            _ecoMgr.RestoreCoinsSnapshot(100000);
            _ecoMgr.ResetAccounting();
            DayStatsTracker.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            if (SuperPichangaUI.Activa != null) SuperPichangaUI.Activa.Cerrar();
            CasinoLimites.UsarParaPruebas(null);

            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);

            try
            {
                if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch (Exception) { }
        }

        private static PichangaFisica.Mesa CargarMesaPrueba()
        {
            var mesa = PichangaFisica.CargarMesaDesdeResources();
            if (mesa != null) return mesa;

            string rutaMuestra = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Reports", "Dispatch", "arte", "casino2", "salida", "pinball_mesa.json"));
            Assert.IsTrue(File.Exists(rutaMuestra), "Falta pinball_mesa.json en Resources y en Reports/Dispatch/arte/casino2/salida/.");
            return PichangaFisica.CargarMesa(File.ReadAllText(rutaMuestra));
        }

        [Test]
        public void Anillo_OrdenDeLas20Casillas()
        {
            Assert.AreEqual(PichangaLogica.TipoCasilla.Acumulado, PichangaLogica.ObtenerCasilla(0).Tipo);
            Assert.AreEqual(PichangaLogica.TipoCasilla.AlPalo, PichangaLogica.ObtenerCasilla(1).Tipo);
            for (int e = 0; e < 8; e++)
            {
                var c1 = PichangaLogica.ObtenerCasilla(2 + e);
                var c2 = PichangaLogica.ObtenerCasilla(10 + e);
                Assert.AreEqual(PichangaLogica.TipoCasilla.Equipo, c1.Tipo);
                Assert.AreEqual(e, c1.Equipo);
                Assert.AreEqual(PichangaLogica.TipoCasilla.Equipo, c2.Tipo);
                Assert.AreEqual(e, c2.Equipo);
            }
            Assert.AreEqual(PichangaLogica.TipoCasilla.TiraDeNuevo, PichangaLogica.ObtenerCasilla(18).Tipo);
            Assert.AreEqual(PichangaLogica.TipoCasilla.LaCopa, PichangaLogica.ObtenerCasilla(19).Tipo);
        }

        [Test]
        public void RetornoTeorico_Apuesta500Pozo2000_Exacto()
        {
            double rtp = PichangaLogica.RetornoTeorico(500, 2000);
            double rtpConAporte = PichangaLogica.RetornoTeoricoConAportePozo(500, 2000);
            Assert.AreEqual(0.95789, rtp, 0.0015);
            Assert.AreEqual(0.96789, rtpConAporte, 0.0015);
        }

        [Test]
        public void Simulacion200000JugadasAzar_CercaDelTeorico()
        {
            var logica = new PichangaLogica(new System.Random(20261227));
            int[] apuesta = { 1, 1, 0, 0, 0, 0, 0, 0 }; // $500
            const int jugadas = 200000;
            const int pozo = 2000;
            long ganadoTotal = 0;

            for (int i = 0; i < jugadas; i++)
                ganadoTotal += logica.SimularJugadaCompleta(apuesta, pozo).PremioTotal;

            double real = ganadoTotal / (double)(jugadas * 500L);
            double teorico = PichangaLogica.RetornoTeorico(500, pozo);
            Assert.LessOrEqual(Math.Abs(real - teorico), 0.03,
                $"Retorno simulado {real:0.0000} alejado del teórico {teorico:0.0000}.");
        }

        [Test]
        public void Pozo_SubeSeGuardaYVuelveA2000()
        {
            var lim = CasinoLimites.Actual;
            Assert.AreEqual(2000, lim.PozoPichanga);

            lim.AportarPozoPichanga(500);
            Assert.AreEqual(2005, lim.PozoPichanga);

            lim.AportarPozoPichanga(250);
            Assert.AreEqual(2007, lim.PozoPichanga);
            Assert.AreEqual(50, lim.PozoCentavosPichanga);

            lim.AportarPozoPichanga(250);
            Assert.AreEqual(2010, lim.PozoPichanga);
            Assert.AreEqual(0, lim.PozoCentavosPichanga);

            var recargado = new CasinoLimites(lim.RutaArchivo);
            Assert.AreEqual(2010, recargado.PozoPichanga);

            int cobrado = recargado.CobrarPozoPichanga();
            Assert.AreEqual(2010, cobrado);
            Assert.AreEqual(2000, recargado.PozoPichanga);
            Assert.AreEqual(0, recargado.PozoCentavosPichanga);
        }

        [Test]
        public void ArchivoViejoSinPozo_ParteEn2000YNoSeCae()
        {
            string ruta = Path.Combine(_tempDir, "viejo.json");
            File.WriteAllText(ruta, "{\"dia\":1,\"gastadoHoy\":500,\"ganadoHoy\":0,\"partidasPagadasHoy\":0,\"mejorPremio\":0,\"mejorPuntaje\":0}");
            var lim = new CasinoLimites(ruta);
            Assert.AreEqual(2000, lim.PozoPichanga);
            Assert.AreEqual(0, lim.PozoCentavosPichanga);
            Assert.AreEqual(0, lim.MejorPuntajePichanga);
        }

        [Test]
        public void CobroYPremioUnaSolaVez_AlCerrarAMitad()
        {
            var ui = SuperPichangaUI.Abrir();
            int antes = _ecoMgr.Coins;

            ui.ApostarEquipo(0);
            ui.ApostarEquipo(1);
            Assert.IsTrue(ui.LanzarConCargaParaQa(0.8f));
            Assert.AreEqual(antes - 500, _ecoMgr.Coins, "Debe cobrar $500 al lanzar la primera bolita.");
            Assert.AreEqual(2005, CasinoLimites.Actual.PozoPichanga, "El pozo debe subir 1% ($5).");

            // Fijamos resultado determinista en equipo 0 (casilla 2) sin manipular en juego real
            var fHoyo = typeof(SuperPichangaUI).GetField("_hoyoRespaldo", BindingFlags.Instance | BindingFlags.NonPublic);
            var fK = typeof(SuperPichangaUI).GetField("_kPendiente", BindingFlags.Instance | BindingFlags.NonPublic);
            fHoyo.SetValue(ui, 1); // casillaInicial = 0
            fK.SetValue(ui, 2);    // (0 + 40 + 2) % 20 = 2 -> equipo 0 -> x8 * 250 = 2000

            ui.Cerrar();
            Assert.AreEqual(antes - 500 + 2000, _ecoMgr.Coins, "Al cerrar debe acreditar el premio una sola vez.");

            ui.AcreditarPremioPendiente();
            Assert.AreEqual(antes - 500 + 2000, _ecoMgr.Coins, "No debe duplicar el premio.");
        }

        [Test]
        public void LimiteDiario_Tope20000YMinimoCaja()
        {
            var lim = CasinoLimites.Actual;
            lim.RegistrarApuesta(19750, diaOverride: 1);
            Assert.IsFalse(lim.PuedeApostar(500, 100000, out string motivo, diaOverride: 1));
            Assert.AreEqual(CasinoLimites.MensajeTopeDiario, motivo);
            Assert.IsFalse(lim.PuedeApostar(500, TarjetaCtm.CajaIntocable + 200, out _));
        }

        [Test]
        public void Fisica_300Lanzamientos_TodosEnHoyoEnMenosDe30s_Y_AlMenos14HoyosDistintos()
        {
            var mesa = CargarMesaPrueba();
            var hoyosDistintos = new HashSet<int>();
            const int total = 300;

            for (int i = 0; i < total; i++)
            {
                var fisica = new PichangaFisica(mesa, new System.Random(1000 + i));
                float carga = 0.4f + (0.8f * i) / (total - 1);
                fisica.Lanzar(carga);

                float tiempoSimulado = 0f;
                while (!fisica.Terminada && tiempoSimulado < 30f)
                {
                    if (fisica.EnSalida)
                        fisica.Lanzar(carga);

                    fisica.Avanzar(PichangaFisica.PasoFijo);
                    tiempoSimulado += PichangaFisica.PasoFijo;

                    Assert.GreaterOrEqual(fisica.PosBola.x, 0f, $"Bola {i} salió por izquierda.");
                    Assert.LessOrEqual(fisica.PosBola.x, mesa.Ancho, $"Bola {i} salió por derecha.");
                    Assert.GreaterOrEqual(fisica.PosBola.y, 0f, $"Bola {i} salió por arriba.");
                    Assert.LessOrEqual(fisica.PosBola.y, mesa.Alto, $"Bola {i} salió por abajo.");
                }

                Assert.IsTrue(fisica.Terminada, $"Lanzamiento {i} (carga {carga:0.00}s) no terminó en hoyo antes de 30s.");
                hoyosDistintos.Add(fisica.HoyoCapturado);
            }

            Assert.GreaterOrEqual(hoyosDistintos.Count, 14,
                $"Solo cayeron en {hoyosDistintos.Count} hoyos distintos (se exigen >= 14).");
        }

        [Test]
        public void Fisica_CargaMinima_VuelveASalida()
        {
            var mesa = CargarMesaPrueba();
            var fisica = new PichangaFisica(mesa, new System.Random(55));
            fisica.Lanzar(0.02f);

            for (int s = 0; s < 240 * 5 && !fisica.EnSalida; s++)
                fisica.Avanzar(PichangaFisica.PasoFijo);

            Assert.IsTrue(fisica.EnSalida, "Una carga mínima debe volver a la salida sin costo.");
            Assert.IsFalse(fisica.Terminada);
        }

        [Test]
        public void Fisica_Compuerta_NoDejaVolverAlCarril()
        {
            var mesa = CargarMesaPrueba();
            var fisica = new PichangaFisica(mesa, new System.Random(77));
            fisica.Lanzar(0.95f);

            bool entroAMesa = false;
            for (int s = 0; s < 240 * 10 && !fisica.Terminada; s++)
            {
                fisica.Avanzar(PichangaFisica.PasoFijo);
                if (fisica.PosBola.x < 230f) entroAMesa = true;
                if (entroAMesa)
                {
                    bool enCarrilSalida = fisica.PosBola.x > 236f && fisica.PosBola.y > 90f;
                    Assert.IsFalse(enCarrilSalida, "La compuerta no debe dejar volver la bolita al carril de salida.");
                }
            }
            Assert.IsTrue(entroAMesa, "Con carga 0.95s la bolita debe entrar a la mesa.");
        }

        [Test]
        public void AccionPichanga_AbreSuperPichangaUI()
        {
            InteriorLocalInteraccion.EjecutarAccion("pichanga", "casino_peso_perdido");
            Assert.IsTrue(SuperPichangaUI.Abierta, "La acción pichanga debe abrir SuperPichangaUI.");
            SuperPichangaUI.Activa.Cerrar();
        }
    }
}
#endif
