using System;
using System.IO;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.Casino
{
    [Serializable]
    public sealed class CasinoEstadoArchivo
    {
        public int dia;
        public int gastadoHoy;
        public int ganadoHoy;
        public int partidasPagadasHoy;
        public int mejorPremio;
        public int mejorPuntaje;
        public int pozoPichanga = 2000;
        public int pozoCentavos;
        public int mejorPuntajePichanga;
    }

    /// <summary>
    /// Controla los límites diarios, la caja mínima intocable y la persistencia atómica
    /// del casino en su propio archivo JSON (Casino/casino.json).
    /// </summary>
    public sealed class CasinoLimites
    {
        public const int MaxPerdidaNetaDiaria = 20000;
        public const string MensajeTopeDiario = "Por hoy ya está. La casa prefiere que vuelvas mañana.";

        private static CasinoLimites _actual;
        public static CasinoLimites Actual
        {
            get
            {
                if (_actual == null) _actual = new CasinoLimites(RutaPorDefecto);
                return _actual;
            }
        }

        public static string RutaPorDefecto =>
            Path.Combine(Application.persistentDataPath, "Casino", "casino.json");

        public static void UsarParaPruebas(CasinoLimites instancia)
        {
            _actual = instancia;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _actual = null;
        }

        private readonly string _rutaArchivo;
        private CasinoEstadoArchivo _datos;

        public CasinoLimites(string rutaArchivo = null)
        {
            _rutaArchivo = string.IsNullOrEmpty(rutaArchivo) ? RutaPorDefecto : rutaArchivo;
            Cargar();
        }

        public string RutaArchivo => _rutaArchivo;
        public int Dia => _datos.dia;
        public int GastadoHoy => _datos.gastadoHoy;
        public int GanadoHoy => _datos.ganadoHoy;
        public int NetoHoy => _datos.ganadoHoy - _datos.gastadoHoy;
        public int PerdidaNetaHoy => Math.Max(0, _datos.gastadoHoy - _datos.ganadoHoy);
        public int PartidasPagadasHoy => _datos.partidasPagadasHoy;
        public int PartidasRestantesHoy => Math.Max(0, JuntaYGanaMetas.MaxPartidasPagadasPorDia - _datos.partidasPagadasHoy);
        public int MejorPremio => _datos.mejorPremio;
        public int MejorPuntaje => _datos.mejorPuntaje;
        public int PozoPichanga => Math.Max(PichangaLogica.PozoInicial, _datos.pozoPichanga);
        public int PozoCentavosPichanga => Mathf.Clamp(_datos.pozoCentavos, 0, 99);
        public int MejorPuntajePichanga => _datos.mejorPuntajePichanga;
        public bool HuboJuegoHoy => _datos.gastadoHoy > 0 || _datos.ganadoHoy > 0 || _datos.partidasPagadasHoy > 0;

        public static int DiaActualDelJuego()
        {
            if (SaveManager.ExistingInstance != null && SaveManager.ExistingInstance.CurrentSave != null)
                return Math.Max(1, SaveManager.ExistingInstance.CurrentSave.currentDay);
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                return Math.Max(1, SaveManager.Instance.CurrentSave.currentDay);
            return 1;
        }

        public void SincronizarDia(int? diaOverride = null)
        {
            int diaActual = diaOverride ?? DiaActualDelJuego();
            if (_datos.dia != diaActual)
            {
                _datos.dia = diaActual;
                _datos.gastadoHoy = 0;
                _datos.ganadoHoy = 0;
                _datos.partidasPagadasHoy = 0;
                Guardar();
            }
        }

        /// <summary>Margen que aún se puede perder hoy antes de llegar a $20.000.</summary>
        public int MargenPerdidaDisponible(int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            int perdidaActual = _datos.gastadoHoy - _datos.ganadoHoy;
            return Math.Max(0, MaxPerdidaNetaDiaria - perdidaActual);
        }

        public bool PuedeApostar(int monto, int saldoActual, out string motivo, bool esJuntaPagada = false, int? diaOverride = null)
        {
            SincronizarDia(diaOverride);

            if (monto <= 0)
            {
                motivo = "El monto debe ser mayor que cero.";
                return false;
            }

            if (esJuntaPagada && _datos.partidasPagadasHoy >= JuntaYGanaMetas.MaxPartidasPagadasPorDia)
            {
                motivo = "Ya jugaste las 3 partidas pagadas de hoy.";
                return false;
            }

            if (saldoActual - monto < TarjetaCtm.CajaIntocable)
            {
                motivo = $"Debes dejar al menos {ChileanCurrency.Format(TarjetaCtm.CajaIntocable)} en la caja.";
                return false;
            }

            long perdidaProyectada = (long)_datos.gastadoHoy + monto - _datos.ganadoHoy;
            if (perdidaProyectada > MaxPerdidaNetaDiaria)
            {
                motivo = MensajeTopeDiario;
                return false;
            }

            motivo = string.Empty;
            return true;
        }

        public void RegistrarApuesta(int monto, bool esJuntaPagada = false, int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            if (monto > 0) _datos.gastadoHoy += monto;
            if (esJuntaPagada) _datos.partidasPagadasHoy++;
            Guardar();
        }

        public void RegistrarPremio(int premio, int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            if (premio > 0)
            {
                _datos.ganadoHoy += premio;
                if (premio > _datos.mejorPremio)
                    _datos.mejorPremio = premio;
                Guardar();
            }
        }

        public void RegistrarPuntajeJunta(int puntaje, int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            if (puntaje > _datos.mejorPuntaje)
            {
                _datos.mejorPuntaje = puntaje;
                Guardar();
            }
        }

        public void AportarPozoPichanga(int apuestaPagada, int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            if (apuestaPagada <= 0) return;
            if (_datos.pozoPichanga < PichangaLogica.PozoInicial)
                _datos.pozoPichanga = PichangaLogica.PozoInicial;

            // 1% de apuestaPagada en pesos equivale exactamente a apuestaPagada en centavos.
            int totalCentavos = Math.Max(0, _datos.pozoCentavos) + apuestaPagada;
            _datos.pozoPichanga += totalCentavos / 100;
            _datos.pozoCentavos = totalCentavos % 100;
            Guardar();
        }

        public int CobrarPozoPichanga(int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            int pozo = PozoPichanga;
            _datos.pozoPichanga = PichangaLogica.PozoInicial;
            _datos.pozoCentavos = 0;
            Guardar();
            return pozo;
        }

        public void RegistrarPuntajePichanga(int puntaje, int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            if (puntaje > _datos.mejorPuntajePichanga)
            {
                _datos.mejorPuntajePichanga = puntaje;
                Guardar();
            }
        }

        /// <summary>
        /// Borra lo que pertenece a la partida anterior (topes del día y pozo). Los récords se conservan.
        /// </summary>
        public void ReiniciarParaPartidaNueva()
        {
            _datos.dia = DiaActualDelJuego();
            _datos.gastadoHoy = 0;
            _datos.ganadoHoy = 0;
            _datos.partidasPagadasHoy = 0;
            _datos.pozoPichanga = PichangaLogica.PozoInicial;
            _datos.pozoCentavos = 0;
            Guardar();
        }

        public void Cargar()
        {
            _datos = new CasinoEstadoArchivo { dia = DiaActualDelJuego() };
            try
            {
                if (!File.Exists(_rutaArchivo)) return;
                string json = File.ReadAllText(_rutaArchivo);
                if (string.IsNullOrWhiteSpace(json)) return;
                var leido = JsonUtility.FromJson<CasinoEstadoArchivo>(json);
                if (leido != null)
                {
                    _datos = leido;
                    if (_datos.gastadoHoy < 0) _datos.gastadoHoy = 0;
                    if (_datos.ganadoHoy < 0) _datos.ganadoHoy = 0;
                    if (_datos.partidasPagadasHoy < 0) _datos.partidasPagadasHoy = 0;
                    if (_datos.mejorPremio < 0) _datos.mejorPremio = 0;
                    if (_datos.mejorPuntaje < 0) _datos.mejorPuntaje = 0;
                    if (_datos.pozoPichanga < PichangaLogica.PozoInicial)
                    {
                        _datos.pozoPichanga = PichangaLogica.PozoInicial;
                        _datos.pozoCentavos = 0;
                    }
                    if (_datos.pozoCentavos < 0 || _datos.pozoCentavos >= 100)
                        _datos.pozoCentavos = Mathf.Clamp(_datos.pozoCentavos, 0, 99);
                    if (_datos.mejorPuntajePichanga < 0) _datos.mejorPuntajePichanga = 0;
                }
            }
            catch (Exception)
            {
                _datos = new CasinoEstadoArchivo { dia = DiaActualDelJuego() };
            }
        }

        public void Guardar()
        {
            try
            {
                string dir = Path.GetDirectoryName(_rutaArchivo);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tmp = _rutaArchivo + ".tmp";
                string json = JsonUtility.ToJson(_datos, true);
                File.WriteAllText(tmp, json);

                if (File.Exists(_rutaArchivo))
                    File.Replace(tmp, _rutaArchivo, null);
                else
                    File.Move(tmp, _rutaArchivo);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CasinoLimites] No se pudo guardar casino.json: " + ex.Message);
            }
        }
    }
}
