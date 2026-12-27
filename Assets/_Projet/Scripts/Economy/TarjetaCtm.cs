using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    public struct SimulacionPrestamo
    {
        public long comision;
        public long cuota;
        public long ultimaCuota;
        public long total;
    }

    public struct ResumenCierreTarjeta
    {
        public int cobrado;
        public int cobradoDebito;
        public int atrasado;
        public int deudaAtrasada;
        public int terminados;
        public int recargoNuevo;
        public int recargoTotal;
        public int nivelMora;
        public bool perdono;
    }

    /// <summary>
    /// Tarjeta de crédito CTM del Banco Patito: préstamos en cuotas con cobro automático al cerrar cada día trabajado.
    /// Nunca deja saldo negativo, nunca se corta la cocina y no se quitan muebles, recetas ni ingredientes.
    /// </summary>
    public static class TarjetaCtm
    {
        public const int CupoBase = 100000;
        public const int CupoPorNivel = 25000;
        public const int CupoMaximo = 500000;
        public const int PrestamoMinimo = 10000;
        public const int MultiploPrestamo = 1000;
        public const int MaxPrestamos = 3;
        public const int CajaIntocable = 10000;
        public const float TasaRecargo = 0.05f;
        public const float TasaMoraDiaria = 0.02f;
        public const float TopeRecargoTasa = 0.30f;
        public const int DiasMedioCupo = 7;

        public static readonly int[] PlazosValidos = { 3, 6, 12 };

        private static SaveData Partida => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        public static int NivelActual =>
            ProgressionManager.Instance != null
                ? ProgressionManager.Instance.CurrentLevel
                : (Partida != null ? Partida.level : 1);

        public static bool Activa =>
            Partida != null && Partida.tutorialCompleted && NivelActual >= RestaurantPayments.CardUnlockLevel;

        public static int Cupo(int nivel)
        {
            if (nivel < RestaurantPayments.CardUnlockLevel) return 0;
            long calc = CupoBase + (long)(nivel - RestaurantPayments.CardUnlockLevel) * CupoPorNivel;
            return (int)Math.Min(CupoMaximo, calc);
        }

        public static int CupoActual
        {
            get
            {
                int baseCupo = Cupo(NivelActual);
                var save = Partida;
                if (save != null && save.creditPenaltyDays > 0)
                    return ((baseCupo / 2) / MultiploPrestamo) * MultiploPrestamo;
                return baseCupo;
            }
        }

        public static int MayorDiasMora
        {
            get
            {
                var save = Partida;
                if (save == null) return 0;
                var lista = AsegurarLista(save);
                int max = 0;
                for (int i = 0; i < lista.Count; i++)
                    if (lista[i].diasMora > max) max = lista[i].diasMora;
                return max;
            }
        }

        public static int NivelMora => NivelDeMora(MayorDiasMora);

        public static int NivelDeMora(int dias)
        {
            if (dias <= 0) return 0;
            if (dias == 1) return 1;
            if (dias == 2) return 2;
            if (dias < 5) return 3;
            return 4;
        }

        public static IReadOnlyList<CreditLoanSaveEntry> Prestamos
        {
            get
            {
                var save = Partida;
                return save != null ? AsegurarLista(save) : Array.Empty<CreditLoanSaveEntry>();
            }
        }

        public static int CantidadPrestamos
        {
            get
            {
                var save = Partida;
                return save != null ? AsegurarLista(save).Count : 0;
            }
        }

        public static int CupoUsado
        {
            get
            {
                var save = Partida;
                if (save == null) return 0;
                var lista = AsegurarLista(save);
                long usado = 0;
                for (int i = 0; i < lista.Count; i++)
                    usado += CapitalFaltante(lista[i]);
                return (int)Math.Min(int.MaxValue, usado);
            }
        }

        public static int CupoDisponible
        {
            get
            {
                if (!Activa) return 0;
                int libre = Math.Max(0, CupoActual - CupoUsado);
                return (libre / MultiploPrestamo) * MultiploPrestamo;
            }
        }

        public static bool TieneAtraso
        {
            get
            {
                var save = Partida;
                if (save == null) return false;
                var lista = AsegurarLista(save);
                for (int i = 0; i < lista.Count; i++)
                    if (lista[i].vencidas > 0) return true;
                return false;
            }
        }

        public static int Deuda
        {
            get
            {
                var save = Partida;
                if (save == null) return 0;
                var lista = AsegurarLista(save);
                long total = 0;
                for (int i = 0; i < lista.Count; i++)
                {
                    var p = lista[i];
                    for (int c = p.pagadas + 1; c <= p.cuotas; c++)
                        total += CuotaNumero(p, c);
                    total += p.recargo;
                }
                return (int)Math.Min(int.MaxValue, total);
            }
        }

        /// <summary>
        /// La comisión (5 % a 3 cuotas, 10 % a 6, 18 % a 12) es siempre mayor que lo que da el ahorro
        /// en ese plazo (1 % diario compuesto: 3,03 %, 6,15 % y 12,68 %), así nadie gana plata
        /// pidiendo prestado y guardando en el Banco Patito.
        /// </summary>
        public static double TasaComision(int cuotas)
        {
            switch (cuotas)
            {
                case 3: return 0.05;
                case 6: return 0.10;
                case 12: return 0.18;
                default: return -1.0;
            }
        }

        public static bool EsPlazoValido(int cuotas) => TasaComision(cuotas) > 0.0;

        public static long CuotaNumero(CreditLoanSaveEntry prestamo, int i)
        {
            if (prestamo == null || prestamo.cuotas <= 0 || i < 1 || i > prestamo.cuotas) return 0L;
            long total = Math.Max(0L, prestamo.capital) + Math.Max(0L, prestamo.comision);
            long baseCuota = (total / prestamo.cuotas / 10L) * 10L;
            if (i < prestamo.cuotas) return baseCuota;
            return total - baseCuota * (prestamo.cuotas - 1);
        }

        public static SimulacionPrestamo Simular(int monto, int cuotas)
        {
            if (monto <= 0 || !EsPlazoValido(cuotas)) return default;
            double tasa = TasaComision(cuotas);
            long comision = (long)(Math.Round(monto * tasa / 10.0, MidpointRounding.AwayFromZero) * 10.0);
            long total = (long)monto + comision;
            long cuota = (total / cuotas / 10L) * 10L;
            long ultima = total - cuota * (cuotas - 1);
            return new SimulacionPrestamo
            {
                comision = comision,
                cuota = cuota,
                ultimaCuota = ultima,
                total = total
            };
        }

        public static bool PuedePedir(int monto, int cuotas, out string motivo)
        {
            var save = Partida;
            if (save == null || EconomyManager.Instance == null)
            {
                motivo = "No hay una partida activa.";
                return false;
            }
            if (!save.tutorialCompleted)
            {
                motivo = "Termina el tutorial primero.";
                return false;
            }
            if (NivelActual < RestaurantPayments.CardUnlockLevel)
            {
                motivo = $"Tu tarjeta CTM se activa en el nivel {RestaurantPayments.CardUnlockLevel}.";
                return false;
            }
            var lista = AsegurarLista(save);
            if (TieneAtraso)
            {
                motivo = "Tienes cuotas atrasadas. Págalas antes de pedir otro préstamo.";
                return false;
            }
            if (lista.Count >= MaxPrestamos)
            {
                motivo = $"Ya tienes {MaxPrestamos} préstamos activos.";
                return false;
            }
            if (!EsPlazoValido(cuotas))
            {
                motivo = "Elige un plazo de 3, 6 o 12 cuotas.";
                return false;
            }
            if (monto < PrestamoMinimo)
            {
                motivo = $"El préstamo mínimo es de {ChileanCurrency.Format(PrestamoMinimo)}.";
                return false;
            }
            if (monto % MultiploPrestamo != 0)
            {
                motivo = $"El monto debe ser múltiplo de {ChileanCurrency.Format(MultiploPrestamo)}.";
                return false;
            }
            int disponible = CupoDisponible;
            if (monto > disponible)
            {
                motivo = $"Tu cupo disponible es de {ChileanCurrency.Format(disponible)}.";
                return false;
            }

            motivo = string.Empty;
            return true;
        }

        public static bool Pedir(int monto, int cuotas, out string mensaje)
        {
            if (!PuedePedir(monto, cuotas, out mensaje)) return false;

            var save = Partida;
            var caja = EconomyManager.Instance;
            var lista = AsegurarLista(save);
            SimulacionPrestamo sim = Simular(monto, cuotas);
            int diaActual = Math.Max(save.currentDay, save.creditLastDay);
            if (diaActual <= 0) diaActual = 1;

            lista.Add(new CreditLoanSaveEntry
            {
                capital = monto,
                comision = (int)Math.Min(int.MaxValue, sim.comision),
                cuotas = cuotas,
                pagadas = 0,
                vencidas = 0,
                recargo = 0,
                diaPedido = diaActual
            });

            caja.SettleDeferredIncome(monto); // no cuenta como venta ni para misiones
            RestaurantPayments.AnotarMovimiento("CTM: te prestaron plata", monto);
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("tarjeta_ctm");
            mensaje = $"Te depositaron {ChileanCurrency.Format(monto)} en tu caja.";
            return true;
        }

        /// <summary>
        /// Al cerrar el restaurante: usa el mismo día trabajado que CuentasDelMes (boleta más nueva).
        /// Cobra cuotas completas primero a los préstamos más antiguos y sin bajar la caja de CajaIntocable;
        /// si la caja no alcanza, cobra la cuota completa desde el ahorro (sin mezclar ambos en la misma cuota).
        /// </summary>
        public static ResumenCierreTarjeta CerrarDia()
        {
            var resumen = default(ResumenCierreTarjeta);
            var save = Partida;
            var caja = EconomyManager.Instance;
            if (save == null || !save.tutorialCompleted) return resumen;

            var lista = AsegurarLista(save);

            int dia = save.receipts != null && save.receipts.Count > 0 && save.receipts[0] != null
                ? save.receipts[0].day
                : 0;
            if (dia <= 0 || dia <= save.creditLastDay) return resumen;

            save.creditLastDay = dia;
            if (save.creditPenaltyDays > 0)
                save.creditPenaltyDays--;

            if (lista.Count == 0)
            {
                if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("tarjeta_ctm");
                return resumen;
            }

            bool teniaCastigo = MayorDiasMora > 0 || save.creditReported;
            var nuevaHoy = new bool[lista.Count];

            // a) Vence la cuota del día
            for (int i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                if (dia > p.diaPedido && p.pagadas + p.vencidas < p.cuotas)
                {
                    p.vencidas++;
                    nuevaHoy[i] = true;
                }
            }

            // b) Cobro automático: primero caja (respetando CajaIntocable), luego ahorro completo (sin mezclar)
            for (int i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                while (p.vencidas > 0 && p.pagadas < p.cuotas)
                {
                    long cuota = CuotaNumero(p, p.pagadas + 1);
                    long totalAPagar = cuota + p.recargo;
                    if (totalAPagar <= 0 || totalAPagar > int.MaxValue) break;
                    int monto = (int)totalAPagar;

                    bool pagadaDeCaja = caja != null
                        && (long)caja.Coins - monto >= CajaIntocable
                        && caja.SpendCoins(monto, CoinSpendSource.DevolucionPrestamo);
                    bool pagadaDeDebito = false;
                    if (!pagadaDeCaja && save.bankSavings >= monto)
                    {
                        save.bankSavings -= monto;
                        save.bankInterestBase = Math.Min(save.bankInterestBase, save.bankSavings);
                        pagadaDeDebito = true;
                    }

                    if (!pagadaDeCaja && !pagadaDeDebito) break;

                    long gastoCuota = Math.Max(0L, cuota - CapitalDeCuota(p, p.pagadas + 1)) + Math.Max(0L, p.recargo);
                    EstadisticasJugador.RegistrarGasto(gastoCuota);

                    p.pagadas++;
                    p.vencidas--;
                    p.recargo = 0;
                    resumen.cobrado = SafeAdd(resumen.cobrado, monto);
                    if (pagadaDeDebito)
                        resumen.cobradoDebito = SafeAdd(resumen.cobradoDebito, monto);
                }
            }

            // c) Si sigue atrasada: diasMora sube 1 y se aplican recargos/mora. Si quedó al día: diasMora vuelve a 0.
            for (int i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                if (p.vencidas > 0 && p.pagadas < p.cuotas)
                {
                    p.diasMora++;
                    if (nuevaHoy[i])
                    {
                        int indiceCuotaVencida = p.pagadas + p.vencidas;
                        long cuotaVencida = CuotaNumero(p, indiceCuotaVencida);
                        int recargo = AgregarRecargoConLimite(p, CalcularRecargo(cuotaVencida));
                        resumen.recargoNuevo = SafeAdd(resumen.recargoNuevo, recargo);
                    }
                    if (p.diasMora >= 2)
                    {
                        long baseAtrasada = MontoAtrasoDePrestamo(p);
                        int interesMora = AgregarRecargoConLimite(p, CalcularInteresMora(baseAtrasada));
                        resumen.recargoNuevo = SafeAdd(resumen.recargoNuevo, interesMora);
                    }
                    resumen.atrasado = SafeAdd(resumen.atrasado, (int)Math.Min(int.MaxValue, CuotaNumero(p, p.pagadas + 1)));
                    resumen.recargoTotal = SafeAdd(resumen.recargoTotal, p.recargo);
                    resumen.deudaAtrasada = SafeAdd(resumen.deudaAtrasada, (int)Math.Min(int.MaxValue, MontoAtrasoDePrestamo(p)));
                }
                else
                {
                    p.diasMora = 0;
                }
            }

            for (int i = lista.Count - 1; i >= 0; i--)
            {
                if (lista[i].pagadas >= lista[i].cuotas)
                {
                    lista.RemoveAt(i);
                    resumen.terminados++;
                }
            }

            resumen.nivelMora = NivelMora;
            if (resumen.nivelMora >= 4 && !save.creditReported)
            {
                save.creditReported = true;
                if (caja != null) caja.ModifyReputation(-10);
            }

            if (!TieneAtraso)
            {
                AlPonerseAlDia(save);
                if (teniaCastigo) resumen.perdono = true;
            }

            int cobradoCaja = resumen.cobrado - resumen.cobradoDebito;
            if (cobradoCaja > 0)
                RestaurantPayments.AnotarMovimiento("CTM: cuota de tarjeta", -cobradoCaja);
            if (resumen.cobradoDebito > 0)
                RestaurantPayments.AnotarMovimiento("CTM: cuota con débito", -resumen.cobradoDebito);

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("tarjeta_ctm");
            return resumen;
        }

        public static int MontoAtraso(int indice)
        {
            var save = Partida;
            if (save == null) return 0;
            var lista = AsegurarLista(save);
            if (indice < 0 || indice >= lista.Count) return 0;
            return (int)Math.Min(int.MaxValue, MontoAtrasoDePrestamo(lista[indice]));
        }

        public static bool PagarAtraso(int indice, bool conDebito = false)
        {
            var save = Partida;
            if (save == null) return false;
            var lista = AsegurarLista(save);
            if (indice < 0 || indice >= lista.Count) return false;
            var p = lista[indice];
            if (p.vencidas <= 0) return false;

            int total = MontoAtraso(indice);
            if (total <= 0) return false;

            if (conDebito)
            {
                if (!BancoAhorro.PagarConDebito(total, "CTM: pago de atraso")) return false;
            }
            else
            {
                var caja = EconomyManager.Instance;
                if (caja == null || !caja.SpendCoins(total, CoinSpendSource.DevolucionPrestamo)) return false;
                RestaurantPayments.AnotarMovimiento("CTM: pago de atraso", -total);
            }

            long gastoAtraso = Math.Max(0L, p.recargo);
            for (int k = 1; k <= p.vencidas && p.pagadas + k <= p.cuotas; k++)
            {
                int idxCuota = p.pagadas + k;
                gastoAtraso += Math.Max(0L, CuotaNumero(p, idxCuota) - CapitalDeCuota(p, idxCuota));
            }
            EstadisticasJugador.RegistrarGasto(gastoAtraso);

            p.pagadas = Math.Min(p.cuotas, p.pagadas + p.vencidas);
            p.vencidas = 0;
            p.recargo = 0;
            p.diasMora = 0;
            if (p.pagadas >= p.cuotas) lista.RemoveAt(indice);
            AlPonerseAlDia(save);

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("tarjeta_ctm");
            return true;
        }

        public static int MontoPagarTodo(int indice)
        {
            var save = Partida;
            if (save == null) return 0;
            var lista = AsegurarLista(save);
            if (indice < 0 || indice >= lista.Count) return 0;
            var p = lista[indice];
            int restantes = p.cuotas - p.pagadas;
            if (restantes <= 0) return 0;

            int capitalFaltante = CapitalFaltante(p);
            int comisionPagada = (int)((long)p.comision * p.pagadas / p.cuotas);
            int comisionRestante = Math.Max(0, p.comision - comisionPagada);
            int cuotasComision = Math.Min(restantes, p.vencidas + 1);
            int comisionCobrada = (int)Math.Min(comisionRestante, ((long)p.comision * cuotasComision + p.cuotas - 1) / p.cuotas);

            long total = (long)capitalFaltante + p.recargo + comisionCobrada;
            return (int)Math.Min(int.MaxValue, total);
        }

        public static bool PagarTodo(int indice, bool conDebito = false)
        {
            var save = Partida;
            if (save == null) return false;
            var lista = AsegurarLista(save);
            if (indice < 0 || indice >= lista.Count) return false;

            int total = MontoPagarTodo(indice);
            if (total <= 0) return false;

            if (conDebito)
            {
                if (!BancoAhorro.PagarConDebito(total, "CTM: pago total anticipado")) return false;
            }
            else
            {
                var caja = EconomyManager.Instance;
                if (caja == null || !caja.SpendCoins(total, CoinSpendSource.DevolucionPrestamo)) return false;
                RestaurantPayments.AnotarMovimiento("CTM: pago total anticipado", -total);
            }

            long gastoTotal = Math.Max(0L, total - CapitalFaltante(lista[indice]));
            EstadisticasJugador.RegistrarGasto(gastoTotal);

            lista.RemoveAt(indice);
            AlPonerseAlDia(save);
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("tarjeta_ctm");
            return true;
        }

        public static int CapitalFaltante(CreditLoanSaveEntry p)
        {
            if (p == null || p.cuotas <= 0 || p.capital <= 0) return 0;
            long pagado = (long)p.capital * Math.Min(p.pagadas, p.cuotas) / p.cuotas;
            return (int)Math.Max(0L, p.capital - pagado);
        }

        private static long CapitalDeCuota(CreditLoanSaveEntry p, int i)
        {
            if (p == null || p.cuotas <= 0 || p.capital <= 0 || i < 1 || i > p.cuotas) return 0L;
            long baseCap = p.capital / p.cuotas;
            return i < p.cuotas ? baseCap : p.capital - baseCap * (p.cuotas - 1);
        }

        private static long MontoAtrasoDePrestamo(CreditLoanSaveEntry p)
        {
            if (p == null || p.vencidas <= 0) return 0L;
            long total = p.recargo;
            for (int k = 1; k <= p.vencidas && p.pagadas + k <= p.cuotas; k++)
                total += CuotaNumero(p, p.pagadas + k);
            return total;
        }

        private static void AlPonerseAlDia(SaveData save)
        {
            if (save == null || TieneAtraso) return;
            if (save.creditReported)
            {
                save.creditReported = false;
                save.creditPenaltyDays = DiasMedioCupo;
            }
        }

        private static int TopeRecargo(CreditLoanSaveEntry p)
        {
            if (p == null || p.capital <= 0) return 0;
            long tope = (long)Math.Floor(p.capital * (double)(decimal)TopeRecargoTasa);
            return (int)Math.Min(int.MaxValue, Math.Max(0L, tope));
        }

        private static int AgregarRecargoConLimite(CreditLoanSaveEntry p, int recargoDeseado)
        {
            if (p == null || recargoDeseado <= 0) return 0;
            int tope = TopeRecargo(p);
            int margen = Math.Max(0, tope - p.recargoAcumulado);
            int aplicado = Math.Min(recargoDeseado, margen);
            if (aplicado <= 0) return 0;
            p.recargo = SafeAdd(p.recargo, aplicado);
            p.recargoAcumulado = SafeAdd(p.recargoAcumulado, aplicado);
            return aplicado;
        }

        private static int CalcularRecargo(long cuota)
        {
            if (cuota <= 0) return 0;
            long calc = (long)(Math.Round(cuota * (double)(decimal)TasaRecargo / 10.0, MidpointRounding.AwayFromZero) * 10.0);
            return (int)Math.Min(int.MaxValue, Math.Max(0L, calc));
        }

        private static int CalcularInteresMora(long baseAtrasada)
        {
            if (baseAtrasada <= 0) return 0;
            long calc = (long)(Math.Round(baseAtrasada * (double)(decimal)TasaMoraDiaria / 10.0, MidpointRounding.AwayFromZero) * 10.0);
            return (int)Math.Min(int.MaxValue, Math.Max(0L, calc));
        }

        private static int SafeAdd(int a, int b)
        {
            if (b <= 0) return a;
            return b > int.MaxValue - a ? int.MaxValue : a + b;
        }

        private static List<CreditLoanSaveEntry> AsegurarLista(SaveData save)
        {
            if (save.creditLoans == null) save.creditLoans = new List<CreditLoanSaveEntry>();
            if (save.creditLastDay < 0) save.creditLastDay = 0;
            if (save.creditPenaltyDays < 0) save.creditPenaltyDays = 0;

            for (int i = save.creditLoans.Count - 1; i >= 0; i--)
            {
                var p = save.creditLoans[i];
                if (p == null || p.capital <= 0 || p.cuotas <= 0)
                {
                    save.creditLoans.RemoveAt(i);
                    continue;
                }
                if (p.comision < 0) p.comision = 0;
                if (p.pagadas < 0) p.pagadas = 0;
                if (p.pagadas > p.cuotas) p.pagadas = p.cuotas;
                if (p.vencidas < 0) p.vencidas = 0;
                if (p.vencidas > p.cuotas - p.pagadas) p.vencidas = p.cuotas - p.pagadas;
                if (p.recargo < 0) p.recargo = 0;
                if (p.diaPedido < 0) p.diaPedido = 0;
                if (p.diasMora < 0) p.diasMora = 0;
                if (p.recargoAcumulado < 0) p.recargoAcumulado = 0;
            }
            return save.creditLoans;
        }
    }
}
