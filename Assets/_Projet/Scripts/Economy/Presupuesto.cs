using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Presupuesto informativo del restaurante: proyecta cuentas de luz, agua y gas,
    /// suma cuotas próximas de la CTM, calcula lo libre para gastar y gestiona la meta de ampliación.
    /// Solo informa; nunca bloquea compras ni modifica precios.
    /// </summary>
    public static class Presupuesto
    {
        private static SaveData Partida => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        public static int EstimadoProximaBoleta
        {
            get
            {
                if (Partida == null) return 0;

                long gastado = Math.Max(0L, (long)CuentasDelMes.LlevasGastado);
                int diasPorBoleta = Math.Max(1, CuentasDelMes.DiasPorBoleta);
                int diasFaltantes = Mathf.Clamp(CuentasDelMes.DiasParaProximaBoleta, 0, diasPorBoleta);
                int diasPasados = diasPorBoleta - diasFaltantes;
                if (CuentasDelMes.HayDiaEnCurso)
                    diasPasados = Math.Min(diasPorBoleta, diasPasados + 1);

                decimal proyectado = diasPasados <= 0
                    ? gastado
                    : (decimal)gastado * diasPorBoleta / diasPasados;

                if (CuentasDelMes.ProximaEsLaPrimera)
                    proyectado /= 2m;

                long redondeado = (long)(Math.Round(proyectado / 10m, MidpointRounding.AwayFromZero) * 10m);
                if (redondeado < 0L) redondeado = 0L;
                return (int)Math.Min(int.MaxValue, redondeado);
            }
        }

        public static int CuotasProximos7Dias
        {
            get
            {
                if (Partida == null) return 0;

                var prestamos = TarjetaCtm.Prestamos;
                var sucursal = PrestamoSucursal.Prestamos;
                bool hayTarjeta = prestamos != null && prestamos.Count > 0;
                bool haySucursal = sucursal != null && sucursal.Count > 0;
                if (!hayTarjeta && !haySucursal) return 0;

                int ventana = Math.Max(1, CuentasDelMes.DiasPorBoleta);
                long total = 0L;

                if (hayTarjeta)
                {
                    for (int i = 0; i < prestamos.Count; i++)
                    {
                        CreditLoanSaveEntry p = prestamos[i];
                        if (p == null || p.cuotas <= 0) continue;

                        total += Math.Max(0L, (long)TarjetaCtm.MontoAtraso(i));

                        int pagadas = Math.Clamp(p.pagadas, 0, p.cuotas);
                        int vencidas = Math.Clamp(p.vencidas, 0, p.cuotas - pagadas);
                        int futuras = Math.Max(0, p.cuotas - pagadas - vencidas);
                        int aContar = Math.Min(ventana, futuras);

                        for (int k = 1; k <= aContar; k++)
                        {
                            total += Math.Max(0L, TarjetaCtm.CuotaNumero(p, pagadas + vencidas + k));
                        }
                    }
                }

                if (haySucursal)
                {
                    for (int i = 0; i < sucursal.Count; i++)
                    {
                        CreditLoanSaveEntry p = sucursal[i];
                        if (p == null || p.cuotas <= 0) continue;

                        total += Math.Max(0L, (long)PrestamoSucursal.MontoAtraso(i));

                        int pagadas = Math.Clamp(p.pagadas, 0, p.cuotas);
                        int vencidas = Math.Clamp(p.vencidas, 0, p.cuotas - pagadas);
                        int futuras = Math.Max(0, p.cuotas - pagadas - vencidas);
                        int aContar = Math.Min(ventana, futuras);

                        for (int k = 1; k <= aContar; k++)
                        {
                            total += Math.Max(0L, PrestamoSucursal.CuotaNumero(p, pagadas + vencidas + k));
                        }
                    }
                }

                return (int)Math.Min(int.MaxValue, Math.Max(0L, total));
            }
        }

        public static int Comprometido
        {
            get
            {
                if (Partida == null) return 0;
                long total = Math.Max(0L, (long)CuentasDelMes.Total)
                    + Math.Max(0L, (long)EstimadoProximaBoleta)
                    + Math.Max(0L, (long)CuotasProximos7Dias)
                    + Math.Max(0L, (long)SueldoAyudante.PendienteYProximo7Dias);
                return (int)Math.Min(int.MaxValue, total);
            }
        }

        public static int LibreParaGastar
        {
            get
            {
                if (Partida == null || EconomyManager.Instance == null) return 0;
                long caja = Math.Max(0L, (long)EconomyManager.Instance.Coins);
                long libre = Math.Max(0L, caja - Comprometido);
                return (int)Math.Min(int.MaxValue, libre);
            }
        }

        public static ExpansionSO MetaActual
        {
            get
            {
                var save = Partida;
                if (save == null) return null;

                List<ExpansionSO> pendientes = ObtenerPendientesOrdenadas();
                if (pendientes.Count == 0) return null;

                if (!string.IsNullOrEmpty(save.savingsGoalId))
                {
                    for (int i = 0; i < pendientes.Count; i++)
                    {
                        if (string.Equals(pendientes[i].expansionID, save.savingsGoalId, StringComparison.OrdinalIgnoreCase))
                            return pendientes[i];
                    }
                }

                return pendientes[0];
            }
        }

        public static bool TieneMasDeUnaMeta => Partida != null && ObtenerPendientesOrdenadas().Count > 1;

        public static ExpansionSO MetaSiguiente()
        {
            var save = Partida;
            if (save == null) return null;

            List<ExpansionSO> pendientes = ObtenerPendientesOrdenadas();
            if (pendientes.Count == 0) return null;

            ExpansionSO actual = MetaActual;
            int idx = actual != null ? pendientes.IndexOf(actual) : 0;
            if (idx < 0) idx = 0;

            int siguienteIdx = (idx + 1) % pendientes.Count;
            ExpansionSO siguiente = pendientes[siguienteIdx];
            save.savingsGoalId = siguiente.expansionID;

            if (SaveManager.Instance != null)
                SaveManager.Instance.RequestSaveSoon("presupuesto");

            return siguiente;
        }

        public static float ProgresoMeta
        {
            get
            {
                if (Partida == null) return 0f;
                ExpansionSO meta = MetaActual;
                if (meta == null) return 0f;

                long precio = Math.Max(0L, (long)meta.costGold);
                if (precio <= 0L) return 1f;

                long disponible = (long)LibreParaGastar + Math.Max(0L, (long)BancoAhorro.Saldo);
                double ratio = (double)disponible / precio;
                if (ratio <= 0.0) return 0f;
                if (ratio >= 1.0) return 1f;
                return (float)ratio;
            }
        }

        public static int FaltaParaMeta
        {
            get
            {
                if (Partida == null) return 0;
                ExpansionSO meta = MetaActual;
                if (meta == null) return 0;

                long precio = Math.Max(0L, (long)meta.costGold);
                long disponible = (long)LibreParaGastar + Math.Max(0L, (long)BancoAhorro.Saldo);
                long falta = Math.Max(0L, precio - disponible);
                return (int)Math.Min(int.MaxValue, falta);
            }
        }

        public static string Consejo()
        {
            if (Partida == null || EconomyManager.Instance == null) return string.Empty;

            if (TarjetaCtm.TieneAtraso)
                return "Primero ponte al día con la CTM, que cada día sale más caro.";

            if (CuentasDelMes.HayPorPagar)
                return "Tienes la boleta de luz, agua y gas sin pagar.";

            long caja = Math.Max(0L, (long)EconomyManager.Instance.Coins);
            if (Comprometido > caja)
                return "Ojo: lo que viene es más que lo que tienes en la caja.";

            if (MetaActual != null && FaltaParaMeta == 0)
                return "Ya te alcanza para tu meta y para pagar las cuentas.";

            int dias = CuentasDelMes.DiasParaProximaBoleta;
            if (dias <= 2)
            {
                if (dias <= 1)
                    return "La boleta llega mañana. No te gastes todo.";
                return $"La boleta llega en {dias} días. No te gastes todo.";
            }

            if (MetaActual == null)
                return "Vas bien. Guarda un poco cada día.";

            return "Vas bien. Guarda un poco cada día para tu meta.";
        }

        private static List<ExpansionSO> ObtenerPendientesOrdenadas()
        {
            var result = new List<ExpansionSO>();
            ExpansionManager mgr = ExpansionManager.Instance;
            if (mgr == null) return result;

            List<ExpansionSO> all = mgr.GetAllExpansions();
            if (all == null) return result;

            for (int i = 0; i < all.Count; i++)
            {
                ExpansionSO exp = all[i];
                if (exp == null || string.IsNullOrEmpty(exp.expansionID)) continue;
                if (mgr.IsExpansionUnlocked(exp.expansionID)) continue;
                result.Add(exp);
            }

            result.Sort((a, b) =>
            {
                int cmp = a.costGold.CompareTo(b.costGold);
                return cmp != 0 ? cmp : string.Compare(a.expansionID, b.expansionID, StringComparison.OrdinalIgnoreCase);
            });

            return result;
        }
    }
}
