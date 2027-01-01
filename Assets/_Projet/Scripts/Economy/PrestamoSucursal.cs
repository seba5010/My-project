using System;
using System.Collections.Generic;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    public struct ResumenCierrePrestamoSucursal
    {
        public int cobrado;
        public int cobradoDebito;
        public int atrasado;
        public int deudaAtrasada;
        public int terminados;
        public int recargoNuevo;
        public int recargoTotal;
    }

    /// <summary>
    /// Préstamo para el local en el segundo piso del Banco Patito.
    /// Disponible desde nivel 5 tras el tutorial; uno a la vez, con cobro automático al cerrar.
    /// Nunca apaga la cocina, ni la máquina de tarjetas, ni baja la reputación.
    /// </summary>
    public static class PrestamoSucursal
    {
        public const int NivelMinimo = 5;
        public const int CupoBase = 200000;
        public const int CupoPorNivel = 100000;
        public const int CupoMaximo = 1000000;
        public const int PrestamoMinimo = 50000;
        public const int MultiploPrestamo = 10000;
        public const int MaxPrestamos = 1;
        public const float TasaRecargo = 0.03f;
        public const float TopeRecargoTasa = 0.20f;

        public static readonly int[] PlazosValidos = { 7, 14, 28 };

        private static SaveData Partida => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        public static int NivelActual =>
            ProgressionManager.Instance != null
                ? ProgressionManager.Instance.CurrentLevel
                : (Partida != null ? Partida.level : 1);

        public static bool Activo =>
            Partida != null && Partida.tutorialCompleted && NivelActual >= NivelMinimo;

        public static int Cupo(int nivel)
        {
            if (nivel < NivelMinimo) return 0;
            long calc = CupoBase + (long)(nivel - NivelMinimo) * CupoPorNivel;
            return (int)Math.Min(CupoMaximo, calc);
        }

        public static int CupoActual => Cupo(NivelActual);

        public static IReadOnlyList<CreditLoanSaveEntry> Prestamos
        {
            get
            {
                var save = Partida;
                return save != null ? AsegurarLista(save) : Array.Empty<CreditLoanSaveEntry>();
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

        public static int CupoDisponible
        {
            get
            {
                if (!Activo || Cantidad >= MaxPrestamos) return 0;
                return (CupoActual / MultiploPrestamo) * MultiploPrestamo;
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

        public static double TasaComision(int cuotas)
        {
            switch (cuotas)
            {
                case 7: return 0.04;
                case 14: return 0.08;
                case 28: return 0.15;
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
            if (NivelActual < NivelMinimo)
            {
                motivo = $"Este préstamo se abre en el nivel {NivelMinimo}.";
                return false;
            }
            if (TarjetaCtm.TieneAtraso)
            {
                motivo = "Tienes cuotas atrasadas en tu tarjeta CTM. Págalas primero.";
                return false;
            }
            var lista = AsegurarLista(save);
            if (lista.Count >= MaxPrestamos)
            {
                motivo = "Ya tienes un préstamo para el local activo.";
                return false;
            }
            if (!EsPlazoValido(cuotas))
            {
                motivo = "Elige un plazo de 7, 14 o 28 cuotas.";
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
            int disponible = CupoActual;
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
            int diaActual = Math.Max(save.currentDay, save.branchLoanLastDay);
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

            caja.SettleDeferredIncome(monto);
            RestaurantPayments.AnotarMovimiento("Préstamo local: te prestaron plata", monto);
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("prestamo_sucursal");
            mensaje = $"Te depositaron {ChileanCurrency.Format(monto)} en tu caja.";
            return true;
        }

        /// <summary>
        /// Al cerrar el restaurante: cobra primero de caja (respetando CajaIntocable) y luego de ahorro (sin mezclar).
        /// Si no alcanza, aplica 3 % de recargo sobre esa cuota una sola vez por cuota, con tope de 20 % del capital.
        /// Nunca apaga la cocina, ni la máquina de tarjetas, ni baja la reputación.
        /// </summary>
        public static ResumenCierrePrestamoSucursal CerrarDia()
        {
            var resumen = default(ResumenCierrePrestamoSucursal);
            var save = Partida;
            var caja = EconomyManager.Instance;
            if (save == null || !save.tutorialCompleted) return resumen;

            var lista = AsegurarLista(save);

            int dia = save.receipts != null && save.receipts.Count > 0 && save.receipts[0] != null
                ? save.receipts[0].day
                : 0;
            if (dia <= 0 || dia <= save.branchLoanLastDay) return resumen;

            save.branchLoanLastDay = dia;
            if (lista.Count == 0)
            {
                if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("prestamo_sucursal");
                return resumen;
            }

            var nuevaHoy = new bool[lista.Count];

            for (int i = 0; i < lista.Count; i++)
            {
                var p = lista[i];
                if (dia > p.diaPedido && p.pagadas + p.vencidas < p.cuotas)
                {
                    p.vencidas++;
                    nuevaHoy[i] = true;
                }
            }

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
                        && (long)caja.Coins - monto >= TarjetaCtm.CajaIntocable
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

            int cobradoCaja = resumen.cobrado - resumen.cobradoDebito;
            if (cobradoCaja > 0)
                RestaurantPayments.AnotarMovimiento("Préstamo local: cuota pagada", -cobradoCaja);
            if (resumen.cobradoDebito > 0)
                RestaurantPayments.AnotarMovimiento("Préstamo local: cuota con débito", -resumen.cobradoDebito);

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("prestamo_sucursal");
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
                if (!BancoAhorro.PagarConDebito(total, "Préstamo local: pago de atraso")) return false;
            }
            else
            {
                var caja = EconomyManager.Instance;
                if (caja == null || !caja.SpendCoins(total, CoinSpendSource.DevolucionPrestamo)) return false;
                RestaurantPayments.AnotarMovimiento("Préstamo local: pago de atraso", -total);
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

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("prestamo_sucursal");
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
            return (int)Math.Min(int.MaxValue, Math.Max(0L, total));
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
                if (!BancoAhorro.PagarConDebito(total, "Préstamo local: pago total anticipado")) return false;
            }
            else
            {
                var caja = EconomyManager.Instance;
                if (caja == null || !caja.SpendCoins(total, CoinSpendSource.DevolucionPrestamo)) return false;
                RestaurantPayments.AnotarMovimiento("Préstamo local: pago total anticipado", -total);
            }

            long gastoTotal = Math.Max(0L, total - CapitalFaltante(lista[indice]));
            EstadisticasJugador.RegistrarGasto(gastoTotal);

            lista.RemoveAt(indice);
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("prestamo_sucursal");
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

        private static int SafeAdd(int a, int b)
        {
            if (b <= 0) return a;
            return b > int.MaxValue - a ? int.MaxValue : a + b;
        }

        private static List<CreditLoanSaveEntry> AsegurarLista(SaveData save)
        {
            if (save.branchLoans == null) save.branchLoans = new List<CreditLoanSaveEntry>();
            if (save.branchLoanLastDay < 0) save.branchLoanLastDay = 0;

            for (int i = save.branchLoans.Count - 1; i >= 0; i--)
            {
                var p = save.branchLoans[i];
                if (p == null || p.capital <= 0 || p.cuotas <= 0)
                {
                    save.branchLoans.RemoveAt(i);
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
            return save.branchLoans;
        }
    }
}
