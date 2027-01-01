using System;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.Workers;

namespace VillaDelChef.Economy
{
    /// <summary>Resumen del cierre de un día para el sueldo del ayudante.</summary>
    public struct ResumenCierreSueldo
    {
        public bool ContoDia;
        public int MontoPorQuincena;
        public int MontoPorFinDeMes;
        public bool QuedoAburrido;
        public bool HayReclamo;
    }

    /// <summary>
    /// Sueldo del ayudante: sueldo mínimo mensual chileno, pagado por quincena y fin de mes.
    /// Lo ganado se junta día a día (solo días trabajados con ayudante contratado y tutorial
    /// completo). Al vencer una fecha pasa a PorPagar, con 2 días de gracia; pasada la gracia
    /// el ayudante se aburre y deja de trabajar hasta que le paguen.
    /// El estado vive en PlayerPrefs con la clave de partida (PartidaNuevaLimpieza.Clave),
    /// sin tocar el formato del guardado. Una partida antigua empieza sin deuda.
    /// Nunca deja plata negativa: pagar sin fondos simplemente no ocurre.
    /// </summary>
    public static class SueldoAyudante
    {
        public const int SueldoMinimoMensual = 553553;
        public const int DiasDelMes = 30;
        public const int DiaQuincena = 15;
        public const int DiasDeGracia = 2;

        private static bool _cargado;
        private static string _claveCargada = "";
        private static int _acumulado;
        private static int _porPagar;
        private static int _diasTrabajadosCiclo;
        private static int _diasAtraso;
        private static int _ultimoDiaContado = -1;
        private static bool _restoParaProximaFecha;
        private static int _ultimoDiaReclamo = -1;
        private static bool _hayAyudante;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _cargado = false;
            _claveCargada = "";
            PonerEnCero();
        }

        private static SaveData Partida =>
            SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        private static string Clave(string dato) => PartidaNuevaLimpieza.Clave("sueldo_" + dato);

        private static void PonerEnCero()
        {
            _acumulado = 0;
            _porPagar = 0;
            _diasTrabajadosCiclo = 0;
            _diasAtraso = 0;
            _ultimoDiaContado = -1;
            _restoParaProximaFecha = false;
            _ultimoDiaReclamo = -1;
            _hayAyudante = false;
        }

        private static void AsegurarCargado()
        {
            string prefijo = "";
            try { prefijo = PartidaNuevaLimpieza.Clave("sueldo"); }
            catch (Exception) { prefijo = ""; }

            if (_cargado && string.Equals(_claveCargada, prefijo, StringComparison.Ordinal)) return;
            bool yaHabiaCargado = _cargado;
            _cargado = true;
            _claveCargada = prefijo;

            if (Application.isPlaying)
            {
                _acumulado = Mathf.Max(0, PlayerPrefs.GetInt(Clave("acumulado"), 0));
                _porPagar = Mathf.Max(0, PlayerPrefs.GetInt(Clave("por_pagar"), 0));
                _diasTrabajadosCiclo = Mathf.Clamp(PlayerPrefs.GetInt(Clave("dias_ciclo"), 0), 0, DiasDelMes - 1);
                _diasAtraso = Mathf.Max(0, PlayerPrefs.GetInt(Clave("dias_atraso"), 0));
                _ultimoDiaContado = PlayerPrefs.GetInt(Clave("ultimo_dia"), -1);
                _restoParaProximaFecha = PlayerPrefs.GetInt(Clave("resto_proxima"), 0) != 0;
                _ultimoDiaReclamo = PlayerPrefs.GetInt(Clave("ultimo_reclamo"), -1);
                _hayAyudante = PlayerPrefs.GetInt(Clave("hay_ayudante"), 0) != 0;
            }
            else if (yaHabiaCargado)
            {
                // Cambió la clave de partida (partida nueva): se parte de cero.
                PonerEnCero();
            }
        }

        private static void Guardar()
        {
            if (!Application.isPlaying) return;
            PlayerPrefs.SetInt(Clave("acumulado"), _acumulado);
            PlayerPrefs.SetInt(Clave("por_pagar"), _porPagar);
            PlayerPrefs.SetInt(Clave("dias_ciclo"), _diasTrabajadosCiclo);
            PlayerPrefs.SetInt(Clave("dias_atraso"), _diasAtraso);
            PlayerPrefs.SetInt(Clave("ultimo_dia"), _ultimoDiaContado);
            PlayerPrefs.SetInt(Clave("resto_proxima"), _restoParaProximaFecha ? 1 : 0);
            PlayerPrefs.SetInt(Clave("ultimo_reclamo"), _ultimoDiaReclamo);
            PlayerPrefs.SetInt(Clave("hay_ayudante"), _hayAyudante ? 1 : 0);
            PlayerPrefs.Save();
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("sueldo_ayudante");
        }

        /// <summary>Una partida nueva deja el sueldo en cero. La llama PartidaNuevaLimpieza.</summary>
        public static void ReiniciarParaPartidaNueva()
        {
            AsegurarCargado();
            PonerEnCero();
            Guardar();
        }

        // ------------------------------------------------------------- montos puros

        public static int NivelRestaurante()
        {
            int nivel = Partida != null ? Mathf.Max(1, Partida.level) : 1;
            if (ProgressionManager.Instance != null)
                nivel = Mathf.Max(nivel, ProgressionManager.Instance.CurrentLevel);
            return Mathf.Max(1, nivel);
        }

        /// <summary>Jornada según nivel: 1-2 un cuarto, 3-4 media, 5 o más completa.</summary>
        public static float JornadaPorNivel(int nivelRestaurante)
        {
            if (nivelRestaurante <= 2) return 0.25f;
            if (nivelRestaurante <= 4) return 0.5f;
            return 1f;
        }

        public static string JornadaEtiqueta(int nivelRestaurante)
        {
            if (nivelRestaurante <= 2) return "un cuarto de jornada";
            if (nivelRestaurante <= 4) return "media jornada";
            return "jornada completa";
        }

        public static int SueldoDelMes(int nivelRestaurante) =>
            RedondearDecena(SueldoMinimoMensual * (double)JornadaPorNivel(nivelRestaurante));

        public static int SueldoDelMes() => SueldoDelMes(NivelRestaurante());

        /// <summary>Sueldo mensual × jornada / 30, redondeado a la decena de pesos.</summary>
        public static int SueldoDiario(int nivelRestaurante) =>
            RedondearDecena(SueldoMinimoMensual * (double)JornadaPorNivel(nivelRestaurante) / DiasDelMes);

        public static int SueldoDiario() => SueldoDiario(NivelRestaurante());

        private static int RedondearDecena(double monto)
        {
            double redondeado = Math.Round(monto / 10.0, MidpointRounding.AwayFromZero) * 10.0;
            if (redondeado <= 0.0) return 0;
            return redondeado >= int.MaxValue ? int.MaxValue : (int)redondeado;
        }

        private static int SafeAdd(int a, int b) =>
            b > int.MaxValue - a ? int.MaxValue : a + b;

        // ------------------------------------------------------------- estado

        public static int Acumulado { get { AsegurarCargado(); return _acumulado; } }
        public static int PorPagar { get { AsegurarCargado(); return _porPagar; } }
        public static int DiasTrabajadosCiclo { get { AsegurarCargado(); return _diasTrabajadosCiclo; } }
        public static int DiasAtraso { get { AsegurarCargado(); return _diasAtraso; } }
        public static int UltimoDiaContado { get { AsegurarCargado(); return _ultimoDiaContado; } }

        /// <summary>Todo lo ganado hasta hoy: lo vencido por pagar más lo juntado.</summary>
        public static int TotalExigible { get { AsegurarCargado(); return SafeAdd(_porPagar, _acumulado); } }

        public static bool HayPorPagar => PorPagar > 0;

        /// <summary>Mitad de lo exigible, redondeada hacia arriba como en CuentasDelMes.</summary>
        public static int Mitad
        {
            get
            {
                int total = TotalExigible;
                return total <= 0 ? 0 : total / 2 + total % 2;
            }
        }

        public static int DiasParaProximoPago
        {
            get
            {
                AsegurarCargado();
                int meta = _diasTrabajadosCiclo < DiaQuincena ? DiaQuincena : DiasDelMes;
                return Mathf.Max(0, meta - _diasTrabajadosCiclo);
            }
        }

        /// <summary>Pasada la gracia de 2 días con saldo vencido (el resto pagado a medias espera).</summary>
        public static bool EstaAtrasado
        {
            get
            {
                AsegurarCargado();
                return _porPagar > 0 && !_restoParaProximaFecha && _diasAtraso > DiasDeGracia;
            }
        }

        /// <summary>Con ayudante contratado y atraso vencido: deja de trabajar hasta que le paguen.</summary>
        public static bool EstaAburrido
        {
            get
            {
                AsegurarCargado();
                return EstaAtrasado && _hayAyudante;
            }
        }

        /// <summary>Lo que se acerca en los próximos 7 días: lo juntado más lo que se juntará hasta la próxima fecha.</summary>
        public static int ProximoPagoEnProximos7Dias(int nivelRestaurante)
        {
            AsegurarCargado();
            int dias = DiasParaProximoPago;
            if (dias <= 0 || dias > 7 || !_hayAyudante) return 0;
            long estimado = (long)_acumulado + (long)SueldoDiario(nivelRestaurante) * dias;
            return (int)Math.Min(int.MaxValue, Math.Max(0L, estimado));
        }

        public static int PendienteYProximo7Dias =>
            SafeAdd(PorPagar, ProximoPagoEnProximos7Dias(NivelRestaurante()));

        /// <summary>Refresca si hay ayudante contratado según la partida actual.</summary>
        public static void RefrescarAyudante()
        {
            AsegurarCargado();
            var save = Partida;
            if (save != null) _hayAyudante = save.ResolveHelper() != null;
        }

        // ------------------------------------------------------------- cierre de día

        /// <summary>
        /// Se llama al cerrar el restaurante. Junta el sueldo del día y, al llegar la
        /// quincena o el fin de mes, lo pasa a PorPagar. Sin ayudante o sin tutorial
        /// completo no suma nada, y el mismo día nunca se cuenta dos veces.
        /// </summary>
        public static ResumenCierreSueldo CerrarDia()
        {
            var save = Partida;
            if (save == null) return default;
            int dia = save.receipts != null && save.receipts.Count > 0 && save.receipts[0] != null
                ? save.receipts[0].day : 0;
            var resumen = CerrarDia(save.ResolveHelper() != null, save.tutorialCompleted, dia, NivelRestaurante());
            AplicarEstadoAyudante();
            return resumen;
        }

        /// <summary>Núcleo con los datos del día ya resueltos (lo usan el juego y las pruebas).</summary>
        public static ResumenCierreSueldo CerrarDia(bool hayAyudante, bool tutorialCompleto, int dia, int nivelRestaurante)
        {
            AsegurarCargado();
            var resumen = new ResumenCierreSueldo();
            _hayAyudante = hayAyudante;
            if (!tutorialCompleto || dia <= _ultimoDiaContado || !hayAyudante)
            {
                Guardar();
                return resumen;
            }

            bool estabaAburrido = EstaAtrasado && _hayAyudante;

            _ultimoDiaContado = dia;
            if (estabaAburrido)
            {
                // Sentado no trabaja: ese día no gana sueldo ni avanza la quincena.
                Guardar();
                return resumen;
            }
            resumen.ContoDia = true;
            _acumulado = SafeAdd(_acumulado, SueldoDiario(nivelRestaurante));
            _diasTrabajadosCiclo++;

            bool vencioHoy = false;
            if (_diasTrabajadosCiclo == DiaQuincena || _diasTrabajadosCiclo == DiasDelMes)
            {
                vencioHoy = true;
                int monto = _acumulado;
                _porPagar = SafeAdd(_porPagar, monto);
                _acumulado = 0;
                _restoParaProximaFecha = false;
                if (_diasTrabajadosCiclo == DiaQuincena) resumen.MontoPorQuincena = monto;
                else resumen.MontoPorFinDeMes = monto;
                if (_diasTrabajadosCiclo == DiasDelMes) _diasTrabajadosCiclo = 0;
            }

            if (!vencioHoy && _porPagar > 0 && !_restoParaProximaFecha)
                _diasAtraso++;

            bool ahoraAburrido = EstaAtrasado && _hayAyudante;
            resumen.QuedoAburrido = ahoraAburrido && !estabaAburrido;
            resumen.HayReclamo = _porPagar > 0 && !_restoParaProximaFecha && !ahoraAburrido;

            Guardar();
            return resumen;
        }

        // ------------------------------------------------------------- pagos

        /// <summary>Paga todo lo exigible (lo vencido y lo juntado por adelantado). Sin fondos no paga nada.</summary>
        public static bool Pagar(bool conDebito = false) => Abonar(conDebito, false);

        /// <summary>Paga la mitad: el ayudante vuelve a trabajar y el resto queda para la próxima fecha.</summary>
        public static bool PagarMitad(bool conDebito = false) => Abonar(conDebito, true);

        private static bool Abonar(bool conDebito, bool parcial)
        {
            AsegurarCargado();
            int monto = parcial ? Mitad : TotalExigible;
            if (monto <= 0) return false;

            if (conDebito)
            {
                if (!BancoAhorro.PagarConDebito(monto, "Sueldo del ayudante")) return false;
                EstadisticasJugador.RegistrarGasto(monto);
            }
            else
            {
                var caja = EconomyManager.Instance;
                if (caja == null || !caja.SpendCoins(monto, CoinSpendSource.Otro)) return false;
                RestaurantPayments.AnotarMovimiento("Sueldo del ayudante", -monto);
            }

            // Se paga primero lo vencido y después lo juntado.
            int restante = monto;
            int aPorPagar = Mathf.Min(restante, _porPagar);
            _porPagar -= aPorPagar;
            restante -= aPorPagar;
            _acumulado = Mathf.Max(0, _acumulado - restante);

            if (parcial)
            {
                _diasAtraso = 0;
                _restoParaProximaFecha = true;
            }
            else
            {
                _porPagar = 0;
                _acumulado = 0;
                _diasAtraso = 0;
                _restoParaProximaFecha = false;
            }

            Guardar();
            AplicarEstadoAyudante();
            return true;
        }

        // ------------------------------------------------------------- ayudante en escena

        /// <summary>Le dice al ayudante en escena si debe aburrirse o volver a trabajar.</summary>
        public static void AplicarEstadoAyudante()
        {
            var save = Partida;
            if (save == null) return;
            RefrescarAyudante();
            var manager = WorkerManager.Instance;
            if (manager == null) return;
            WorkerController worker = manager.GetActiveHelper(save);
            if (worker != null) worker.SetAburridoPorSueldo(EstaAburrido);
        }

        /// <summary>Al abrir el día, si hay sueldo en gracia el ayudante reclama una vez con su globo.</summary>
        public static bool ReclamarHoySiCorresponde()
        {
            AsegurarCargado();
            var save = Partida;
            if (save == null || !save.tutorialCompleted) return false;
            if (_porPagar <= 0 || _restoParaProximaFecha || EstaAburrido) return false;
            int dia = Mathf.Max(save.currentDay, _ultimoDiaContado + 1);
            if (dia <= _ultimoDiaReclamo) return false;

            var manager = WorkerManager.Instance;
            WorkerController worker = manager != null ? manager.GetActiveHelper(save) : null;
            if (worker == null) return false;

            _ultimoDiaReclamo = dia;
            Guardar();
            worker.MostrarReclamoSueldo();
            return true;
        }
    }
}
