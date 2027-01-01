using System;
using System.Collections.Generic;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    public struct SimulacionDepositoPlazo
    {
        public long ganancia;
        public long total;
    }

    public struct ResumenCierreDeposito
    {
        public int vencidos;
        public int capitalPagado;
        public int gananciaPagada;
        public int totalPagado;
    }

    /// <summary>
    /// Ahorro a plazo del segundo piso del Banco Patito.
    /// Plazos de 3, 7 y 14 días trabajados con ganancia fija; al vencer pasa al ahorro.
    /// </summary>
    public static class DepositoPlazo
    {
        public const int MontoMinimo = 20000;
        public const int MultiploMonto = 1000;
        public const int MaxDepositos = 3;
        public const int TopeTotal = 500000;

        public static readonly int[] PlazosValidos = { 3, 7, 14 };

        private static SaveData Partida => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        public static IReadOnlyList<TermDepositSaveEntry> Depositos
        {
            get
            {
                var save = Partida;
                return save != null ? AsegurarLista(save) : Array.Empty<TermDepositSaveEntry>();
            }
        }

        public static int Cantidad
        {
            get
            {
                var save = Partida;
                return save != null ? AsegurarLista(save).Count : 0;
            }
        }

        public static int TotalInvertido
        {
            get
            {
                var save = Partida;
                if (save == null) return 0;
                var lista = AsegurarLista(save);
                long suma = 0;
                for (int i = 0; i < lista.Count; i++)
                    suma += Math.Max(0, lista[i].monto);
                return (int)Math.Min(int.MaxValue, suma);
            }
        }

        public static int CupoDisponible
        {
            get
            {
                int libre = Math.Max(0, TopeTotal - TotalInvertido);
                return (libre / MultiploMonto) * MultiploMonto;
            }
        }

        public static int ProximoVencimientoDias
        {
            get
            {
                var save = Partida;
                if (save == null) return 0;
                var lista = AsegurarLista(save);
                if (lista.Count == 0) return 0;
                int min = int.MaxValue;
                for (int i = 0; i < lista.Count; i++)
                {
                    if (lista[i].diasFaltan < min) min = lista[i].diasFaltan;
                }
                return min == int.MaxValue ? 0 : Math.Max(0, min);
            }
        }

        public static double TasaGanancia(int dias)
        {
            switch (dias)
            {
                case 3: return 0.04;
                case 7: return 0.10;
                case 14: return 0.21;
                default: return -1.0;
            }
        }

        public static bool EsPlazoValido(int dias) => TasaGanancia(dias) > 0.0;

        public static SimulacionDepositoPlazo Simular(int monto, int dias)
        {
            if (monto <= 0 || !EsPlazoValido(dias)) return default;
            double tasa = TasaGanancia(dias);
            long ganancia = (long)Math.Round(monto * tasa, MidpointRounding.AwayFromZero);
            return new SimulacionDepositoPlazo
            {
                ganancia = ganancia,
                total = (long)monto + ganancia
            };
        }

        public static bool PuedeAbrir(int monto, int dias, bool conAhorro, out string motivo)
        {
            var save = Partida;
            var caja = EconomyManager.Instance;
            if (save == null || caja == null)
            {
                motivo = "No hay una partida activa.";
                return false;
            }
            if (!EsPlazoValido(dias))
            {
                motivo = "Elige un plazo de 3, 7 o 14 días.";
                return false;
            }
            if (monto < MontoMinimo)
            {
                motivo = $"El mínimo para ahorrar a plazo es {ChileanCurrency.Format(MontoMinimo)}.";
                return false;
            }
            if (monto % MultiploMonto != 0)
            {
                motivo = $"El monto debe ser múltiplo de {ChileanCurrency.Format(MultiploMonto)}.";
                return false;
            }
            var lista = AsegurarLista(save);
            if (lista.Count >= MaxDepositos)
            {
                motivo = $"Ya tienes {MaxDepositos} ahorros a plazo activos.";
                return false;
            }
            if ((long)TotalInvertido + monto > TopeTotal)
            {
                motivo = $"El tope total es {ChileanCurrency.Format(TopeTotal)}. Puedes poner hasta {ChileanCurrency.Format(CupoDisponible)}.";
                return false;
            }
            if (conAhorro)
            {
                if (save.bankSavings < monto)
                {
                    motivo = "No te alcanza la plata en tu ahorro.";
                    return false;
                }
            }
            else
            {
                if ((long)caja.Coins - monto < TarjetaCtm.CajaIntocable)
                {
                    motivo = $"Debes dejar al menos {ChileanCurrency.Format(TarjetaCtm.CajaIntocable)} en la caja.";
                    return false;
                }
            }

            motivo = string.Empty;
            return true;
        }

        public static bool Abrir(int monto, int dias, bool conAhorro, out string mensaje)
        {
            if (!PuedeAbrir(monto, dias, conAhorro, out mensaje)) return false;

            var save = Partida;
            var caja = EconomyManager.Instance;
            var lista = AsegurarLista(save);
            SimulacionDepositoPlazo sim = Simular(monto, dias);

            if (conAhorro)
            {
                if (!BancoAhorro.PagarConDebito(monto, $"Ahorro a plazo ({dias} días)"))
                {
                    mensaje = "No te alcanza la plata en tu ahorro.";
                    return false;
                }
            }
            else
            {
                if (!caja.SpendCoins(monto))
                {
                    mensaje = "No te alcanza la plata en la caja.";
                    return false;
                }
                RestaurantPayments.AnotarMovimiento($"Ahorro a plazo ({dias} días)", -monto);
            }

            int diaActual = Math.Max(save.currentDay, save.branchLastDay);
            if (diaActual <= 0) diaActual = 1;

            lista.Add(new TermDepositSaveEntry
            {
                monto = monto,
                interes = (int)Math.Min(int.MaxValue, sim.ganancia),
                diasTotal = dias,
                diasFaltan = dias,
                diaInicio = diaActual
            });

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("deposito_plazo");
            mensaje = $"Guardaste {ChileanCurrency.Format(monto)} por {dias} días.";
            return true;
        }

        /// <summary>
        /// Al cerrar el restaurante: resta 1 día por día trabajado (usando la boleta más nueva y branchLastDay).
        /// El día en que se abre no cuenta. Al vencer, monto + ganancia pasan al ahorro y solo la ganancia cuenta en estadísticas.
        /// </summary>
        public static ResumenCierreDeposito CerrarDia()
        {
            var resumen = default(ResumenCierreDeposito);
            var save = Partida;
            if (save == null || !save.tutorialCompleted) return resumen;

            var lista = AsegurarLista(save);

            int dia = save.receipts != null && save.receipts.Count > 0 && save.receipts[0] != null
                ? save.receipts[0].day
                : 0;
            if (dia <= 0 || dia <= save.branchLastDay) return resumen;

            save.branchLastDay = dia;
            if (lista.Count == 0)
            {
                if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("deposito_plazo");
                return resumen;
            }

            for (int i = lista.Count - 1; i >= 0; i--)
            {
                var d = lista[i];
                if (dia > d.diaInicio && d.diasFaltan > 0)
                {
                    d.diasFaltan--;
                }

                if (d.diasFaltan <= 0)
                {
                    int capital = Math.Max(0, d.monto);
                    int ganancia = Math.Max(0, d.interes);
                    long suma = (long)capital + ganancia;
                    int acreditado = (int)Math.Min(int.MaxValue - save.bankSavings, suma);
                    save.bankSavings += acreditado;

                    if (ganancia > 0) EstadisticasJugador.RegistrarIngreso(ganancia);
                    if (acreditado > 0) RestaurantPayments.AnotarMovimiento("Plazo fijo vencido", acreditado);

                    resumen.vencidos++;
                    resumen.capitalPagado = SafeAdd(resumen.capitalPagado, capital);
                    resumen.gananciaPagada = SafeAdd(resumen.gananciaPagada, ganancia);
                    resumen.totalPagado = SafeAdd(resumen.totalPagado, acreditado);

                    lista.RemoveAt(i);
                }
            }

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("deposito_plazo");
            return resumen;
        }

        public static bool Romper(int indice, out string mensaje)
        {
            var save = Partida;
            if (save == null)
            {
                mensaje = "No hay una partida activa.";
                return false;
            }
            var lista = AsegurarLista(save);
            if (indice < 0 || indice >= lista.Count)
            {
                mensaje = "Ese ahorro a plazo ya no existe.";
                return false;
            }

            var d = lista[indice];
            int monto = Math.Max(0, d.monto);
            int acreditado = Math.Min(int.MaxValue - save.bankSavings, monto);
            save.bankSavings += acreditado;
            lista.RemoveAt(indice);

            if (acreditado > 0) RestaurantPayments.AnotarMovimiento("Plazo fijo roto antes", acreditado);
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("deposito_plazo");

            mensaje = $"Rompiste el plazo fijo. Volvieron {ChileanCurrency.Format(acreditado)} a tu ahorro, sin ganancia.";
            return true;
        }

        private static int SafeAdd(int a, int b)
        {
            if (b <= 0) return a;
            return b > int.MaxValue - a ? int.MaxValue : a + b;
        }

        private static List<TermDepositSaveEntry> AsegurarLista(SaveData save)
        {
            if (save.termDeposits == null) save.termDeposits = new List<TermDepositSaveEntry>();
            if (save.branchLastDay < 0) save.branchLastDay = 0;

            for (int i = save.termDeposits.Count - 1; i >= 0; i--)
            {
                var d = save.termDeposits[i];
                if (d == null || d.monto <= 0 || d.diasTotal <= 0)
                {
                    save.termDeposits.RemoveAt(i);
                    continue;
                }
                if (d.interes < 0) d.interes = 0;
                if (d.diasFaltan < 0) d.diasFaltan = 0;
                if (d.diasFaltan > d.diasTotal) d.diasFaltan = d.diasTotal;
                if (d.diaInicio < 0) d.diaInicio = 0;
            }
            return save.termDeposits;
        }
    }
}
