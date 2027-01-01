using System;
using VillaDelChef.Economy;

namespace VillaDelChef.Pool
{
    /// <summary>
    /// Reglas y límite diario para apostar contra el bot en Pool (máx. 4 partidas/día,
    /// solo Normal o Difícil, dejando al menos TarjetaCtm.CajaIntocable en la caja).
    /// Se persiste en pool.json mediante PoolRegistro.
    /// </summary>
    public sealed class PoolApuestaBot
    {
        public const int MaxApuestasPorDia = 4;
        public static readonly int[] MontosPermitidos = { 0, 1000, 2000, 5000 };

        public static PoolApuestaBot Actual => new PoolApuestaBot(PoolRegistro.Actual);

        private readonly PoolRegistro _registro;

        public PoolApuestaBot(PoolRegistro registro = null)
        {
            _registro = registro ?? PoolRegistro.Actual;
        }

        public void SincronizarDia(int? diaOverride = null)
        {
            bool tienePartida = diaOverride.HasValue ? diaOverride.Value >= 0 : PoolCuenta.TienePartidaCargada();
            if (!tienePartida) return;

            int dia = diaOverride ?? PoolCuenta.ObtenerDiaActual();
            if (dia < 0) return;

            var d = _registro.Datos;
            if (d.diaApuestasBot != dia)
            {
                d.diaApuestasBot = dia;
                d.apuestasBotHoy = 0;
                _registro.Guardar();
            }
        }

        public int PartidasHoy(int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            return Math.Max(0, _registro.Datos.apuestasBotHoy);
        }

        public int PartidasRestantesHoy(int? diaOverride = null)
        {
            return Math.Max(0, MaxApuestasPorDia - PartidasHoy(diaOverride));
        }

        public bool PuedeApostar(int monto, NivelBotPool nivel, int saldoActual, out string motivo, int? diaOverride = null)
        {
            if (monto == 0)
            {
                motivo = string.Empty;
                return true;
            }

            if (monto < 0)
            {
                motivo = "Monto inválido.";
                return false;
            }

            bool tienePartida = diaOverride.HasValue ? diaOverride.Value >= 0 : PoolCuenta.TienePartidaCargada();
            if (!tienePartida)
            {
                motivo = "Carga una partida para apostar.";
                return false;
            }

            if (nivel == NivelBotPool.Facil)
            {
                motivo = "En Fácil se juega por honor.";
                return false;
            }

            SincronizarDia(diaOverride);
            if (_registro.Datos.apuestasBotHoy >= MaxApuestasPorDia)
            {
                motivo = $"Ya jugaste las {MaxApuestasPorDia} partidas con apuesta de hoy.";
                return false;
            }

            if (saldoActual - monto < TarjetaCtm.CajaIntocable)
            {
                motivo = $"Debes dejar al menos {ChileanCurrency.Format(TarjetaCtm.CajaIntocable)} en la caja.";
                return false;
            }

            motivo = string.Empty;
            return true;
        }

        public void RegistrarPartidaApostada(int? diaOverride = null)
        {
            SincronizarDia(diaOverride);
            _registro.Datos.apuestasBotHoy = Math.Max(0, _registro.Datos.apuestasBotHoy) + 1;
            _registro.Guardar();
        }
    }
}
