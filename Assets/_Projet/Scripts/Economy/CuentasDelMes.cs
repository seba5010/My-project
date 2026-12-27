using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Economy
{
    public enum GastoDeCasa
    {
        CocinaGas = 0,
        Parrilla = 1,
        GasFijo = 2,
        HornoIndustrial = 3,
        Freidora = 4,
        Refrigeracion = 5,
        OtrosElectricos = 6,
        Lavado = 7,
        Vajilla = 8,
        AguaFija = 9
    }

    public enum CuentaDeCasa
    {
        Luz = 0,
        Agua = 1,
        Gas = 2
    }

    /// <summary>
    /// Cuentas de luz, agua y gas del restaurante. Cada 7 días trabajados llega una boleta al Banco Patito.
    /// </summary>
    public static class CuentasDelMes
    {
        public const int DiasPorBoleta = 7;
        public const int DiasDeGracia = 2;
        public const float Recargo = 0.05f;

        private const int CostoLavarUnidad = 25;
        private const int CostoPlatoEntregado = 30;
        private const int FijoRefrigeracion = 600;
        private const int FijoAgua = 200;
        private const int FijoGas = 150;
        private const int CantidadGastos = 10;

        private static bool _escuchando;

        private static SaveData Partida => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => DejarDeEscuchar();

        public static string Empresa(CuentaDeCasa cuenta)
        {
            switch (cuenta)
            {
                case CuentaDeCasa.Luz: return "Chispa Eléctrica";
                case CuentaDeCasa.Agua: return "Aguas Clarita";
                default: return "Gas Fogoncito";
            }
        }

        public static string NombreGasto(GastoDeCasa gasto)
        {
            switch (gasto)
            {
                case GastoDeCasa.CocinaGas: return "Cocina a gas";
                case GastoDeCasa.Parrilla: return "Parrilla";
                case GastoDeCasa.GasFijo: return "Cargo fijo de gas";
                case GastoDeCasa.HornoIndustrial: return "Horno industrial";
                case GastoDeCasa.Freidora: return "Freidora";
                case GastoDeCasa.Refrigeracion: return "Refrigerador y congelador";
                case GastoDeCasa.OtrosElectricos: return "Otros eléctricos";
                case GastoDeCasa.Lavado: return "Lavar ingredientes";
                case GastoDeCasa.Vajilla: return "Lavar los platos";
                case GastoDeCasa.AguaFija: return "Cargo fijo de agua";
                default: return "";
            }
        }

        public static CuentaDeCasa CuentaDe(GastoDeCasa gasto)
        {
            switch (gasto)
            {
                case GastoDeCasa.HornoIndustrial:
                case GastoDeCasa.Freidora:
                case GastoDeCasa.Refrigeracion:
                case GastoDeCasa.OtrosElectricos:
                    return CuentaDeCasa.Luz;
                case GastoDeCasa.Lavado:
                case GastoDeCasa.Vajilla:
                case GastoDeCasa.AguaFija:
                    return CuentaDeCasa.Agua;
                default:
                    return CuentaDeCasa.Gas;
            }
        }

        public static int CostoDeCocinar(StationType tipo, out GastoDeCasa gasto)
        {
            switch (tipo)
            {
                case StationType.Cocina:
                    gasto = GastoDeCasa.CocinaGas;
                    return 130;
                case StationType.Parrilla:
                    gasto = GastoDeCasa.Parrilla;
                    return 150;
                case StationType.HornoIndustrial:
                    gasto = GastoDeCasa.HornoIndustrial;
                    return 200;
                case StationType.Freidora:
                    gasto = GastoDeCasa.Freidora;
                    return 160;
                case StationType.Microondas:
                    gasto = GastoDeCasa.OtrosElectricos;
                    return 60;
                case StationType.Cafetera:
                    gasto = GastoDeCasa.OtrosElectricos;
                    return 50;
                case StationType.Batidora:
                case StationType.Juguera:
                case StationType.Tostadora:
                case StationType.Hervidor:
                    gasto = GastoDeCasa.OtrosElectricos;
                    return 40;
                case StationType.Horno:
                default:
                    gasto = GastoDeCasa.CocinaGas;
                    return 0;
            }
        }

        public static int Total
        {
            get
            {
                var bills = ObtenerBills();
                if (bills == null) return 0;
                return SafeAdd(SumarLista(bills.porPagar), Mathf.Max(0, bills.recargo));
            }
        }

        public static bool HayPorPagar => Total > 0;

        public static int LlevasGastado
        {
            get
            {
                var bills = ObtenerBills();
                return bills != null ? SumarLista(bills.uso) : 0;
            }
        }

        public static int RecargoActual
        {
            get
            {
                var bills = ObtenerBills();
                return bills != null ? Mathf.Max(0, bills.recargo) : 0;
            }
        }

        public static bool Atrasada
        {
            get
            {
                var bills = ObtenerBills();
                return bills != null && SumarLista(bills.porPagar) > 0 && bills.diasAtraso > DiasDeGracia;
            }
        }

        public static int DiasParaProximaBoleta
        {
            get
            {
                var bills = ObtenerBills();
                int contados = bills != null ? Mathf.Max(0, bills.diasContados) : 0;
                return Mathf.Max(0, DiasPorBoleta - contados);
            }
        }

        public static bool EsPrimeraBoleta
        {
            get
            {
                var bills = ObtenerBills();
                return bills != null && bills.emitidas == 1;
            }
        }

        public static bool ProximaEsLaPrimera
        {
            get
            {
                var bills = ObtenerBills();
                return bills == null || bills.emitidas == 0;
            }
        }

        public static bool HayDiaEnCurso
        {
            get
            {
                var save = Partida;
                if (save == null) return false;
                var bills = ObtenerBills();
                if (bills == null) return false;
                int dia = save.receipts != null && save.receipts.Count > 0 && save.receipts[0] != null ? save.receipts[0].day : 0;
                return dia > bills.ultimoDia;
            }
        }

        public static int TotalDe(CuentaDeCasa cuenta)
        {
            var bills = ObtenerBills();
            if (bills == null) return 0;
            int total = 0;
            for (int i = 0; i < CantidadGastos; i++)
            {
                if (CuentaDe((GastoDeCasa)i) == cuenta)
                    total = SafeAdd(total, Mathf.Max(0, bills.porPagar[i]));
            }
            return total;
        }

        public static GastoDeCasa MayorGasto(CuentaDeCasa cuenta)
        {
            var bills = ObtenerBills();
            GastoDeCasa mejor = PrimerGastoDe(cuenta);
            if (bills == null) return mejor;
            int mayorMonto = -1;
            for (int i = 0; i < CantidadGastos; i++)
            {
                var gasto = (GastoDeCasa)i;
                if (CuentaDe(gasto) != cuenta) continue;
                int monto = Mathf.Max(0, bills.porPagar[i]);
                if (monto > mayorMonto)
                {
                    mayorMonto = monto;
                    mejor = gasto;
                }
            }
            return mejor;
        }

        public static void Anotar(GastoDeCasa gasto, int pesos)
        {
            var save = Partida;
            if (save == null || !save.tutorialCompleted || pesos <= 0) return;
            var bills = AsegurarListas(save);
            int idx = (int)gasto;
            bills.uso[idx] = SafeAdd(Mathf.Max(0, bills.uso[idx]), pesos);
        }

        /// <summary>
        /// Se llama al cerrar el restaurante. Suma fijos, avanza días trabajados y emite boleta cada 7 días.
        /// Devuelve true si hoy llegó una boleta nueva.
        /// </summary>
        public static bool CerrarDia()
        {
            var save = Partida;
            if (save == null || !save.tutorialCompleted) return false;
            var bills = AsegurarListas(save);
            int dia = save.receipts != null && save.receipts.Count > 0 && save.receipts[0] != null ? save.receipts[0].day : 0;
            if (dia <= bills.ultimoDia) return false;

            bills.ultimoDia = dia;
            Anotar(GastoDeCasa.Refrigeracion, FijoRefrigeracion);
            Anotar(GastoDeCasa.AguaFija, FijoAgua);
            Anotar(GastoDeCasa.GasFijo, FijoGas);
            bills.diasContados++;

            int deuda = SumarLista(bills.porPagar);
            if (deuda > 0)
            {
                bills.diasAtraso++;
                if (bills.diasAtraso > DiasDeGracia && bills.recargo <= 0)
                {
                    int calculado = (int)(Math.Round(deuda * (double)(decimal)Recargo / 10.0) * 10);
                    bills.recargo = Mathf.Max(0, calculado);
                }
            }

            bool emitidaHoy = false;
            if (bills.diasContados >= DiasPorBoleta)
            {
                bool bienvenida = bills.emitidas == 0;
                for (int i = 0; i < CantidadGastos; i++)
                {
                    int gasto = Mathf.Max(0, bills.uso[i]);
                    if (bienvenida) gasto /= 2;
                    bills.porPagar[i] = SafeAdd(Mathf.Max(0, bills.porPagar[i]), gasto);
                    bills.uso[i] = 0;
                }
                bills.diasContados = 0;
                bills.emitidas++;
                emitidaHoy = true;
            }

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("cuentas");
            return emitidaHoy;
        }

        public static bool Pagar(bool conDebito = false)
        {
            var save = Partida;
            int monto = Total;
            if (save == null || monto <= 0) return false;

            if (conDebito)
            {
                if (!BancoAhorro.PagarConDebito(monto, "Luz, agua y gas")) return false;
                EstadisticasJugador.RegistrarGasto(monto);
            }
            else
            {
                var caja = EconomyManager.Instance;
                if (caja == null || !caja.SpendCoins(monto, CoinSpendSource.Otro)) return false;
                RestaurantPayments.AnotarMovimiento("Luz, agua y gas", -monto);
            }

            var bills = AsegurarListas(save);
            for (int i = 0; i < CantidadGastos; i++) bills.porPagar[i] = 0;
            bills.recargo = 0;
            bills.diasAtraso = 0;

            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("cuentas");
            return true;
        }

        public static void Escuchar()
        {
            if (_escuchando) return;
            _escuchando = true;
            GameEvents.OnCookingStarted += AlCocinar;
            GameEvents.OnFoodWashed += AlLavar;
            GameEvents.OnDishDelivered += AlEntregar;
        }

        public static void DejarDeEscuchar()
        {
            if (!_escuchando) return;
            _escuchando = false;
            GameEvents.OnCookingStarted -= AlCocinar;
            GameEvents.OnFoodWashed -= AlLavar;
            GameEvents.OnDishDelivered -= AlEntregar;
        }

        private static void AlCocinar(object stationObj, RecipeSO recipe)
        {
            if (!(stationObj is CookingStation station)) return;
            StationType tipo = station.stationData != null ? station.stationData.stationType : station.stationType;
            int costo = CostoDeCocinar(tipo, out GastoDeCasa gasto);
            if (costo > 0) Anotar(gasto, costo);
        }

        private static void AlLavar(string rawId, string washedId, int amount)
        {
            if (amount <= 0) return;
            long total = (long)CostoLavarUnidad * amount;
            int pesos = total >= int.MaxValue ? int.MaxValue : (int)total;
            Anotar(GastoDeCasa.Lavado, pesos);
        }

        private static void AlEntregar(object dishInstance, object table)
        {
            Anotar(GastoDeCasa.Vajilla, CostoPlatoEntregado);
        }

        private static UtilityBillsSaveEntry ObtenerBills()
        {
            var save = Partida;
            return save != null ? AsegurarListas(save) : null;
        }

        private static UtilityBillsSaveEntry AsegurarListas(SaveData save)
        {
            if (save.utilityBills == null) save.utilityBills = new UtilityBillsSaveEntry();
            if (save.utilityBills.uso == null) save.utilityBills.uso = new List<int>();
            if (save.utilityBills.porPagar == null) save.utilityBills.porPagar = new List<int>();
            RellenarConCeros(save.utilityBills.uso);
            RellenarConCeros(save.utilityBills.porPagar);
            return save.utilityBills;
        }

        private static void RellenarConCeros(List<int> lista)
        {
            while (lista.Count < CantidadGastos) lista.Add(0);
        }

        private static int SumarLista(List<int> lista)
        {
            if (lista == null) return 0;
            int suma = 0;
            for (int i = 0; i < lista.Count; i++)
                suma = SafeAdd(suma, Mathf.Max(0, lista[i]));
            return suma;
        }

        private static int SafeAdd(int a, int b)
        {
            if (b <= 0) return a;
            return b > int.MaxValue - a ? int.MaxValue : a + b;
        }

        private static GastoDeCasa PrimerGastoDe(CuentaDeCasa cuenta)
        {
            switch (cuenta)
            {
                case CuentaDeCasa.Luz: return GastoDeCasa.HornoIndustrial;
                case CuentaDeCasa.Agua: return GastoDeCasa.Lavado;
                default: return GastoDeCasa.CocinaGas;
            }
        }
    }
}
