#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;
using VillaDelChef.Casino;
using VillaDelChef.Pool;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CASINO")]
    public sealed class PartidaNuevaMinijuegosEditModeTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "vdc_partida_nueva_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch (Exception) { }
        }

        [Test]
        public void Casino_ReiniciaTopesYPozo_ConservaRecords()
        {
            string ruta = Path.Combine(_tempDir, "casino.json");
            var lim = new CasinoLimites(ruta);
            int dia = CasinoLimites.DiaActualDelJuego();

            lim.RegistrarApuesta(5000, esJuntaPagada: true);
            lim.RegistrarPremio(3000);
            lim.RegistrarPuntajeJunta(1234);
            lim.RegistrarPuntajePichanga(5678);
            lim.AportarPozoPichanga(550);
            Assert.AreEqual(2005, lim.PozoPichanga);
            Assert.AreEqual(50, lim.PozoCentavosPichanga);

            lim.ReiniciarParaPartidaNueva();

            foreach (var revisado in new[] { lim, new CasinoLimites(ruta) })
            {
                Assert.AreEqual(dia, revisado.Dia);
                Assert.AreEqual(0, revisado.GastadoHoy);
                Assert.AreEqual(0, revisado.GanadoHoy);
                Assert.AreEqual(0, revisado.PartidasPagadasHoy);
                Assert.AreEqual(PichangaLogica.PozoInicial, revisado.PozoPichanga);
                Assert.AreEqual(0, revisado.PozoCentavosPichanga);
                Assert.AreEqual(3000, revisado.MejorPremio);
                Assert.AreEqual(1234, revisado.MejorPuntaje);
                Assert.AreEqual(5678, revisado.MejorPuntajePichanga);
            }
        }

        [Test]
        public void Pool_ReiniciaPagosTacosYApuestas_ConservaRivales()
        {
            string ruta = Path.Combine(_tempDir, "pool.json");
            var reg = new PoolRegistro(ruta);
            reg.RegistrarResultado("rival_prueba", true);
            reg.RegistrarResultado("rival_prueba", false);
            reg.Datos.ultimoDiaEntrada = 3;
            reg.Datos.ultimoDiaEquipo = 3;
            reg.Datos.tacosComprados.Add("pool_taco_pino");
            reg.Datos.tacoElegido = "pool_taco_pino";
            reg.Datos.diaApuestasBot = 3;
            reg.Datos.apuestasBotHoy = 4;
            reg.Guardar();
            var cuenta = new PoolCuenta(reg);

            reg.ReiniciarParaPartidaNueva();

            Assert.IsFalse(cuenta.TieneTacoPropio);
            Assert.AreEqual(PoolCuenta.TacoArrendadoId, cuenta.TacoActivoId());

            foreach (var revisado in new[] { reg, new PoolRegistro(ruta) })
            {
                Assert.AreEqual(-1, revisado.Datos.ultimoDiaEntrada);
                Assert.AreEqual(-1, revisado.Datos.ultimoDiaEquipo);
                Assert.AreEqual(0, revisado.Datos.tacosComprados.Count);
                Assert.AreEqual("", revisado.Datos.tacoElegido);
                Assert.AreEqual(-1, revisado.Datos.diaApuestasBot);
                Assert.AreEqual(0, revisado.Datos.apuestasBotHoy);
                Assert.AreEqual(1, revisado.ObtenerGanadas("rival_prueba"));
                Assert.AreEqual(2, revisado.ObtenerJugadas("rival_prueba"));
            }
        }
    }
}
#endif
