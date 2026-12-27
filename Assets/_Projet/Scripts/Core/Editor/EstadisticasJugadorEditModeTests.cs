#if UNITY_EDITOR
using System;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;
using VillaDelChef.Social;

namespace VillaDelChef.EditorTests
{
    public class EstadisticasJugadorEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private KitchenTestSaveManager _saveManager;
        private SaveData _save;
        private EconomyManager _caja;
        private EstadisticasJugador _stats;
        private EstadisticasClient _client;

        private string _prevDeviceId;
        private int _prevShareActivity;
        private bool _hadDeviceId;
        private bool _hadShareActivity;
        private Func<string> _prevResolveUrl;

        [SetUp]
        public void SetUp()
        {
            _prevResolveUrl = EstadisticasClient.ResolveUrlBase;
            _hadDeviceId = PlayerPrefs.HasKey(BackendConfig.PreferenciaEquipo);
            _prevDeviceId = PlayerPrefs.GetString(BackendConfig.PreferenciaEquipo, "");
            _hadShareActivity = PlayerPrefs.HasKey(EstadisticasClient.ShareActivityPrefsKey);
            _prevShareActivity = PlayerPrefs.GetInt(EstadisticasClient.ShareActivityPrefsKey, 1);

            PlayerPrefs.DeleteKey(BackendConfig.PreferenciaEquipo);
            PlayerPrefs.SetInt(EstadisticasClient.ShareActivityPrefsKey, 1);

            _scope = new EditModeStaticScope(
                typeof(SaveManager),
                typeof(EconomyManager),
                typeof(EstadisticasJugador),
                typeof(EstadisticasClient));

            _scope.IsolateEvents(typeof(EconomyManager));

            _host = new GameObject("EstadisticasJugadorTests");
            _saveManager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, _saveManager);
            _save = _saveManager.CurrentSave;
            _save.tutorialCompleted = true;
            _save.level = 4;
            _save.experience = 120;
            _save.currentDay = 3;
            _save.playerName = "ChefSecretoNombrePrivado";
            _save.selectedPlayerCharacterID = "camilo";

            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.RestoreCoinsSnapshot(250000); // capital inicial: no debe contar como plata ganada

            _stats = _host.AddComponent<EstadisticasJugador>();
            EditModeStaticScope.InstanceField(typeof(EstadisticasJugador)).SetValue(null, _stats);
            EstadisticasJugador.Escuchar();

            _client = _host.AddComponent<EstadisticasClient>();
            EditModeStaticScope.InstanceField(typeof(EstadisticasClient)).SetValue(null, _client);
            EstadisticasClient.ResolveUrlBase = () => "http://127.0.0.1:8000";
        }

        [TearDown]
        public void TearDown()
        {
            EstadisticasJugador.DejarDeEscuchar();
            EstadisticasClient.ResolveUrlBase = _prevResolveUrl;

            if (_hadDeviceId) PlayerPrefs.SetString(BackendConfig.PreferenciaEquipo, _prevDeviceId);
            else PlayerPrefs.DeleteKey(BackendConfig.PreferenciaEquipo);

            if (_hadShareActivity) PlayerPrefs.SetInt(EstadisticasClient.ShareActivityPrefsKey, _prevShareActivity);
            else PlayerPrefs.DeleteKey(EstadisticasClient.ShareActivityPrefsKey);

            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            _scope.Dispose();
        }

        [Test]
        public void PlataGanadaYGastada_CuentaSoloLoPermitidoEIgnoraMovimientosInternos()
        {
            // Capital inicial no contó
            Assert.AreEqual(0L, _save.totalMoneyEarned);
            Assert.AreEqual(0L, _save.totalMoneySpent);

            // Ventas, propinas y premios sí cuentan
            _caja.RecordServiceIncome(5000, 1000, 500, 0);
            _caja.AddCoins(3000, CoinSource.Recompensa);
            Assert.AreEqual(9500L, _save.totalMoneyEarned);

            // Reembolsos y venta de muebles no cuentan
            _caja.AddCoins(2000, CoinSource.Reembolso);
            _caja.AddCoins(4000, CoinSource.VentaMueble);
            Assert.AreEqual(9500L, _save.totalMoneyEarned);

            // Ahorro (guardar/sacar) no cuenta como gasto ni ganancia
            Assert.IsTrue(BancoAhorro.Guardar(50000));
            Assert.IsTrue(BancoAhorro.Retirar(10000));
            Assert.AreEqual(9500L, _save.totalMoneyEarned);
            Assert.AreEqual(0L, _save.totalMoneySpent);

            // Apuestas (poner, devolver o ganar) no cuentan
            var bolsa = new BolsaApuesta();
            Assert.IsTrue(bolsa.Poner(10000));
            Assert.IsTrue(bolsa.Cerrar(FinApuesta.Ganada, "Rival"));
            Assert.AreEqual(9500L, _save.totalMoneyEarned);
            Assert.AreEqual(0L, _save.totalMoneySpent);

            // Compras y sueldos/otros sí cuentan
            Assert.IsTrue(_caja.SpendCoins(4000, CoinSpendSource.Compra));
            Assert.IsTrue(_caja.SpendCoins(1500, CoinSpendSource.Otro));
            Assert.AreEqual(5500L, _save.totalMoneySpent);

            // Cuentas del mes con débito sí cuentan
            _save.utilityBills.porPagar.Add(2500);
            Assert.IsTrue(CuentasDelMes.Pagar(conDebito: true));
            Assert.AreEqual(8000L, _save.totalMoneySpent);
        }

        [Test]
        public void TarjetaCtm_PedirYDevolverCapitalNoCuenta_SoloComisionYRecargoCuentan()
        {
            Assert.IsTrue(TarjetaCtm.Pedir(30000, 3, out _));
            Assert.AreEqual(0L, _save.totalMoneyEarned, "Préstamo pedido no cuenta como ganado");
            Assert.AreEqual(0L, _save.totalMoneySpent);

            // Pagar todo hoy cobra capital + comisión (5% = 1500 en 3 cuotas, 1 cuota de comisión = 500)
            int montoTotal = TarjetaCtm.MontoPagarTodo(0);
            int capFaltante = TarjetaCtm.CapitalFaltante(_save.creditLoans[0]);
            int gastoEsperado = montoTotal - capFaltante;
            Assert.Greater(gastoEsperado, 0);
            Assert.IsTrue(TarjetaCtm.PagarTodo(0));
            Assert.AreEqual((long)gastoEsperado, _save.totalMoneySpent);
        }

        [Test]
        public void ClientesPlatosYVsMaquina_CuentanCorrectamente()
        {
            GameEvents.TriggerCustomerServed(new object(), true);
            GameEvents.TriggerCustomerServed(new object(), false);
            GameEvents.TriggerDishReady(new object());
            GameEvents.TriggerDishReady(new object());

            EstadisticasJugador.RegistrarResultadoVsMaquina(empate: false, gane: true);
            EstadisticasJugador.RegistrarResultadoVsMaquina(empate: false, gane: false);
            EstadisticasJugador.RegistrarResultadoVsMaquina(empate: true, gane: false);

            Assert.AreEqual(1, _save.customersServedStats);
            Assert.AreEqual(2, _save.dishesCookedTotal);
            Assert.AreEqual(1, _save.vsCpuWins);
            Assert.AreEqual(1, _save.vsCpuLosses);
            Assert.AreEqual(1, _save.vsCpuDraws);
        }

        [Test]
        public void PartidasViejasSinCampos_CarganConCerosSeguros()
        {
            SaveData vieja = JsonUtility.FromJson<SaveData>("{\"level\":7,\"coins\":12345}");
            Assert.IsNotNull(vieja);
            Assert.AreEqual(0L, vieja.playSeconds);
            Assert.AreEqual(0L, vieja.totalMoneyEarned);
            Assert.AreEqual(0L, vieja.totalMoneySpent);
            Assert.AreEqual(0, vieja.customersServedStats);
            Assert.AreEqual(0, vieja.dishesCookedTotal);
            Assert.AreEqual(0, vieja.vsCpuWins);
            Assert.AreEqual(0, vieja.vsCpuLosses);
            Assert.AreEqual(0, vieja.vsCpuDraws);
        }

        [Test]
        public void TiempoJugado_NoSumaEnPausaYSolicitaGuardadoCada30Segundos()
        {
            _saveManager.isSaveDirty = false;
            _stats.TickTiempo(10f, enRestaurante: true, enPausa: true, juegoAlFrente: true);
            _stats.TickTiempo(10f, enRestaurante: true, enPausa: false, juegoAlFrente: false);
            _stats.TickTiempo(10f, enRestaurante: false, enPausa: false, juegoAlFrente: true);
            Assert.AreEqual(0L, _save.playSeconds);
            Assert.IsFalse(_saveManager.isSaveDirty);

            _stats.TickTiempo(15f, enRestaurante: true, enPausa: false, juegoAlFrente: true);
            Assert.AreEqual(15L, _save.playSeconds);
            Assert.IsFalse(_saveManager.isSaveDirty, "No debe guardar antes de los 30 segundos");

            _stats.TickTiempo(15f, enRestaurante: true, enPausa: false, juegoAlFrente: true);
            Assert.AreEqual(30L, _save.playSeconds);
            Assert.IsTrue(_saveManager.isSaveDirty);
        }

        [Test]
        public async Task EstadisticasClient_NoEnviaSinPaseNiConOpcionApagada()
        {
            int llamados = 0;
            _client.EnviarHttpOverride = (_, __, ___) =>
            {
                llamados++;
                return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 200 });
            };

            // Sin device_id guardado (nunca jugó en línea) y sin PedirPaseOverride: no debe enviar
            bool enviadoSinPase = await _client.EnviarSiCorrespondeAsync(100.0);
            Assert.IsFalse(enviadoSinPase);
            Assert.AreEqual(0, llamados);
            Assert.IsFalse(PlayerPrefs.HasKey(BackendConfig.PreferenciaEquipo), "No debe crear pase por su cuenta");

            // Con pase pero opción apagada: tampoco envía
            PlayerPrefs.SetString(BackendConfig.PreferenciaEquipo, "dev_test_123");
            _client.PedirPaseOverride = _ => Task.FromResult("jwt_test");
            EstadisticasClient.CompartirActividadHabilitado = false;
            bool enviadoApagado = await _client.EnviarSiCorrespondeAsync(100.0);
            Assert.IsFalse(enviadoApagado);
            Assert.AreEqual(0, llamados);
        }

        [Test]
        public async Task EstadisticasClient_CuerpoJsonYBackoffHasta10Minutos()
        {
            PlayerPrefs.SetString(BackendConfig.PreferenciaEquipo, "dev_test_123");
            _client.PedirPaseOverride = _ => Task.FromResult("jwt_test");

            _save.playSeconds = 320;
            _save.totalMoneyEarned = 18000;
            _save.totalMoneySpent = 4500;
            _save.customersServedStats = 7;
            _save.dishesCookedTotal = 9;
            _save.vsCpuWins = 2;
            _save.vsCpuLosses = 1;
            _save.vsCpuDraws = 1;

            string cuerpoEnviado = null;
            bool debeFallar = true;
            _client.EnviarHttpOverride = (_, __, json) =>
            {
                cuerpoEnviado = json;
                return Task.FromResult(new SocialHttpResult<string>
                {
                    Ok = !debeFallar,
                    StatusCode = debeFallar ? 500 : 200
                });
            };

            // Fallo 1 -> 60s, Fallo 2 -> 120s, Fallo 3 -> 240s, Fallo 4 -> 480s, Fallo 5 -> 600s (tope)
            Assert.IsFalse(await _client.EnviarSiCorrespondeAsync(100.0));
            Assert.AreEqual(60f, _client.ProximaEsperaSegundos);
            Assert.IsFalse(await _client.EnviarSiCorrespondeAsync(110.0), "Debe respetar espera antes de 60s");

            Assert.IsFalse(await _client.EnviarSiCorrespondeAsync(160.0));
            Assert.AreEqual(120f, _client.ProximaEsperaSegundos);

            Assert.IsFalse(await _client.EnviarSiCorrespondeAsync(280.0));
            Assert.AreEqual(240f, _client.ProximaEsperaSegundos);

            Assert.IsFalse(await _client.EnviarSiCorrespondeAsync(520.0));
            Assert.AreEqual(480f, _client.ProximaEsperaSegundos);

            Assert.IsFalse(await _client.EnviarSiCorrespondeAsync(1000.0));
            Assert.AreEqual(600f, _client.ProximaEsperaSegundos, "Tope máximo de espera: 10 minutos");

            // Éxito resetea el backoff
            debeFallar = false;
            Assert.IsTrue(await _client.EnviarSiCorrespondeAsync(1600.0));
            Assert.AreEqual(60f, _client.ProximaEsperaSegundos);
            Assert.AreEqual(0, _client.FallosConsecutivos);

            Assert.IsNotNull(cuerpoEnviado);
            StringAssert.Contains("\"play_seconds\":320", cuerpoEnviado);
            StringAssert.Contains("\"money_earned\":18000", cuerpoEnviado);
            StringAssert.Contains("\"money_spent\":4500", cuerpoEnviado);
            StringAssert.Contains("\"money_now\":250000", cuerpoEnviado);
            StringAssert.Contains("\"level\":4", cuerpoEnviado);
            StringAssert.Contains("\"xp\":120", cuerpoEnviado);
            StringAssert.Contains("\"day\":3", cuerpoEnviado);
            StringAssert.Contains("\"customers_served\":7", cuerpoEnviado);
            StringAssert.Contains("\"dishes_cooked\":9", cuerpoEnviado);
            StringAssert.Contains("\"vs_cpu_wins\":2", cuerpoEnviado);
            StringAssert.Contains("\"vs_cpu_losses\":1", cuerpoEnviado);
            StringAssert.Contains("\"vs_cpu_draws\":1", cuerpoEnviado);
            StringAssert.Contains("\"character_id\":\"camilo\"", cuerpoEnviado);
            StringAssert.Contains("\"session_id\":\"", cuerpoEnviado);
            StringAssert.DoesNotContain("ChefSecretoNombrePrivado", cuerpoEnviado);
        }
    }
}
#endif
