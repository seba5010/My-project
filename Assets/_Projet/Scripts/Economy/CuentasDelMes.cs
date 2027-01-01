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

        public const int DiasCorteAgua = 5;
        public const int CargoRepoLuz = 5000;
        public const int CargoRepoAgua = 3000;
        public const int CargoParchePelea = 3000;
        public const int CostoBidonLavado = 200;

        private static string ClaveLuz(string dato) => PartidaNuevaLimpieza.Clave("luz_" + dato);
        private static string ClaveAgua(string dato) => PartidaNuevaLimpieza.Clave("agua_" + dato);

        public static int CargoReposicionLuz => Mathf.Max(0, PlayerPrefs.GetInt(ClaveLuz("repo"), 0));
        public static int CargoParcheCurita => Mathf.Max(0, PlayerPrefs.GetInt(ClaveLuz("parche"), 0));
        public static int CargoReposicionAgua => Mathf.Max(0, PlayerPrefs.GetInt(ClaveAgua("repo"), 0));
        public static int CargosPendientes => CargoReposicionLuz + CargoParcheCurita + CargoReposicionAgua;
        public static bool TieneCargosPendientes => CargosPendientes > 0;

        private static int DiaUltimoCorteLuz => PlayerPrefs.GetInt(ClaveLuz("corte_dia"), -1);
        private static int DiaUltimoCorteAgua => PlayerPrefs.GetInt(ClaveAgua("corte_dia"), -1);

        private static void MarcarCorteLuz()
        {
            var bills = ObtenerBills();
            int dia = bills != null ? bills.ultimoDia : -1;
            if (DiaUltimoCorteLuz == dia) return;
            PlayerPrefs.SetInt(ClaveLuz("corte_dia"), dia);
            PlayerPrefs.SetInt(ClaveLuz("repo"), CargoRepoLuz);
            PlayerPrefs.Save();
        }

        private static void MarcarCorteAgua()
        {
            var bills = ObtenerBills();
            int dia = bills != null ? bills.ultimoDia : -1;
            if (DiaUltimoCorteAgua == dia) return;
            PlayerPrefs.SetInt(ClaveAgua("corte_dia"), dia);
            PlayerPrefs.SetInt(ClaveAgua("repo"), CargoRepoAgua);
            PlayerPrefs.Save();
        }

        public static void AplicarParcheCurita()
        {
            PlayerPrefs.SetInt(ClaveLuz("parche"), CargoParchePelea);
            PlayerPrefs.Save();
        }

        private static void LimpiarCargosYPenitencias()
        {
            PlayerPrefs.SetInt(ClaveLuz("repo"), 0);
            PlayerPrefs.SetInt(ClaveLuz("parche"), 0);
            PlayerPrefs.SetInt(ClaveAgua("repo"), 0);
            PlayerPrefs.SetInt(ClaveLuz("visita_resuelta"), -1);
            PlayerPrefs.SetInt(ClaveLuz("pelea_boleta"), -1);
            PlayerPrefs.Save();
        }

        public static bool SinAgua => Partida?.tutorialCompleted == true && HayPorPagar && ObtenerBills().diasAtraso >= DiasCorteAgua &&
            !Managers.TutorialManager.IsTutorialInProgress && !Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive;

        public static bool AvisoCorteAgua => Partida?.tutorialCompleted == true && HayPorPagar && ObtenerBills().diasAtraso == DiasCorteAgua - 1;

        public static int DiasParaCorteLuz
        {
            get
            {
                var bills = ObtenerBills();
                if (bills == null || !HayPorPagar) return 0;
                return Mathf.Max(0, (DiasDeGracia + 1) - bills.diasAtraso);
            }
        }

        public static int DiasParaCorteAgua
        {
            get
            {
                var bills = ObtenerBills();
                if (bills == null || !HayPorPagar) return 0;
                return Mathf.Max(0, DiasCorteAgua - bills.diasAtraso);
            }
        }

        public static bool ServicioCortado => SinLuz || SinAgua;

        /// <summary>Propina que queda para el cliente cuando hay penitencia de confianza.</summary>
        public static int AjustarPropinaPorConfianza(int propina)
        {
            if (propina <= 0 || !ServicioCortado) return propina;
            return propina / 2;
        }

        public static bool PagarBidonLavado()
        {
            if (!SinAgua) return true;
            var caja = EconomyManager.Instance;
            if (caja == null) return true;
            if (caja.Coins < CostoBidonLavado) return false;
            return caja.SpendCoins(CostoBidonLavado, CoinSpendSource.Otro);
        }

        private static string ClaveVisitaResuelta => ClaveLuz("visita_resuelta");
        private static string ClavePeleaBoleta => ClaveLuz("pelea_boleta");

        public static bool PuedePelearPorLuz()
        {
            var bills = ObtenerBills();
            if (bills == null || bills.emitidas <= 0) return false;
            return PlayerPrefs.GetInt(ClavePeleaBoleta, -1) != bills.emitidas;
        }

        public static bool VisitaCorteResuelta()
        {
            var bills = ObtenerBills();
            if (bills == null) return true;
            return PlayerPrefs.GetInt(ClaveVisitaResuelta, -999) == bills.emitidas; // una visita por boleta, no una por día
        }

        public static void MarcarVisitaCorteResuelta()
        {
            var bills = ObtenerBills();
            PlayerPrefs.SetInt(ClaveVisitaResuelta, bills != null ? bills.emitidas : -1);
            PlayerPrefs.Save();
        }

        public static bool GanarPeleaLuz()
        {
            var save = Partida;
            if (save == null) return false;
            var bills = AsegurarListas(save);
            if (bills.emitidas <= 0 || PlayerPrefs.GetInt(ClavePeleaBoleta, -1) == bills.emitidas) return false;
            PlayerPrefs.SetInt(ClavePeleaBoleta, bills.emitidas);
            bills.diasAtraso = 0;
            PlayerPrefs.SetInt(ClaveVisitaResuelta, -1);   // a los tres días vuelve, ya sin opción de pelear
            PlayerPrefs.Save();
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("cuentas");
            return true;
        }

        public static void RegistrarPerdidaPeleaLuz()
        {
            var bills = ObtenerBills();
            if (bills != null) PlayerPrefs.SetInt(ClavePeleaBoleta, bills.emitidas);
            MarcarCorteLuz();
            AplicarParcheCurita();
            MarcarVisitaCorteResuelta();
        }

        public static void RegistrarCorteLuzSinPelea()
        {
            MarcarCorteLuz();
            MarcarVisitaCorteResuelta();
        }

        public static bool DebeMostrarVisitaCorte()
        {
            var save = Partida;
            if (save == null || !save.tutorialCompleted) return false;
            if (Managers.TutorialManager.IsTutorialInProgress) return false;
            if (Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive) return false;
            if (!SinLuz) return false;
            return !VisitaCorteResuelta();
        }

        public static bool TieneLaminasDonVoltio()
        {
            return Resources.Load<Texture2D>("Characters/Pelea/" + HistoriaDonVoltio.PersonajePelea + "_normal") != null;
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
                if (bills == null) return CargosPendientes;
                return SafeAdd(SafeAdd(SumarLista(bills.porPagar), Mathf.Max(0, bills.recargo)), CargosPendientes);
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
                if (bills.diasAtraso >= DiasCorteAgua) MarcarCorteAgua();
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

        private static string ClaveGenerador => PartidaNuevaLimpieza.Clave("generador");
        private static int DiaGenerador => Application.isPlaying ? PlayerPrefs.GetInt(ClaveGenerador, -1) : -1;
        public static bool AvisoCorte => Partida?.tutorialCompleted == true && HayPorPagar && ObtenerBills().diasAtraso == 2;
        public static bool SinLuz => Partida?.tutorialCompleted == true && Atrasada &&
            !Managers.TutorialManager.IsTutorialInProgress && !Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive &&
            DiaGenerador != ObtenerBills().ultimoDia;
        public static int Mitad => Total / 2 + Total % 2;
        public static bool PuedePedirGenerador => SinLuz && DiaGenerador < 0;
        public static bool PedirGenerador()
        {
            if (!Application.isPlaying || !PuedePedirGenerador) return false;
            PlayerPrefs.SetInt(ClaveGenerador, ObtenerBills().ultimoDia);
            PlayerPrefs.Save();
            return true;
        }

        // Tras agotar el generador, una prórroga conserva toda la deuda y el recargo.
        public static bool SolicitarProrroga()
        {
            if (!SinLuz || DiaGenerador < 0 || BancoAhorro.Saldo >= Mitad ||
                EconomyManager.Instance == null || EconomyManager.Instance.Coins >= Mitad) return false;
            ObtenerBills().diasAtraso = DiasDeGracia;
            SaveManager.Instance?.RequestSaveSoon("cuentas");
            return true;
        }

        public static bool Pagar(bool conDebito = false) => Abonar(conDebito, false);
        public static bool PagarMitad(bool conDebito = false) => SinLuz && Abonar(conDebito, true);

        private static bool Abonar(bool conDebito, bool parcial)
        {
            var save = Partida;
            int monto = parcial ? Mitad : Total;
            if (save == null || monto <= 0) return false;
            bool atrasadaAntes = Atrasada;
            bool teniaCorte = SinLuz || CargoReposicionLuz > 0 || CargoParcheCurita > 0;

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
            if (parcial)
            {
                // El recargo y los cargos se pagan primero. Mantener el saldo en sus rubros originales.
                int pagado = Mathf.Max(0, monto - bills.recargo - CargosPendientes);
                for (int i = 0; i < CantidadGastos; i++)
                {
                    int parte = Mathf.Min(pagado, bills.porPagar[i]);
                    pagado -= parte;
                    bills.uso[i] = SafeAdd(bills.uso[i], bills.porPagar[i] - parte);
                }
            }
            for (int i = 0; i < CantidadGastos; i++) bills.porPagar[i] = 0;
            bills.recargo = 0;
            bills.diasAtraso = 0;
            if (parcial)
            {
                // El abono ya incluyó los cargos: no se cobran dos veces. La pelea de esta boleta sigue usada.
                PlayerPrefs.SetInt(ClaveLuz("repo"), 0);
                PlayerPrefs.SetInt(ClaveLuz("parche"), 0);
                PlayerPrefs.SetInt(ClaveAgua("repo"), 0);
                PlayerPrefs.SetInt(ClaveVisitaResuelta, -1);
                PlayerPrefs.Save();
            }
            else
            {
                HistoriaDonVoltio.RegistrarBoletaPagada(!atrasadaAntes && !teniaCorte);
                LimpiarCargosYPenitencias();
            }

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
