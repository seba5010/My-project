using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Save;
using VillaDelChef.Social;
using VillaDelChef.UI;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Acumula estadísticas del jugador en SaveData escuchando los eventos de economía, cocina, clientes y VS.
    /// </summary>
    public sealed class EstadisticasJugador : MonoBehaviour
    {
        public const float IntervaloGuardadoSegundos = 30f;
        private const string RestaurantSceneName = "02_Restaurant";
        private const string RestaurantSceneAltName = "Restaurant";

        private static EstadisticasJugador _instance;
        public static EstadisticasJugador ExistingInstance => _instance;

        private static bool _escuchando;
        private static readonly HashSet<string> _clientesVistos = new HashSet<string>();

        private float _fraccionSegundos;
        private float _segundosSinGuardar;
        private bool _enPausaApp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            DejarDeEscuchar();
            _clientesVistos.Clear();
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (!Application.isPlaying || RuntimeLifecycle.IsQuitting) return;
            EnsureInstance();
        }

        public static EstadisticasJugador EnsureInstance()
        {
            if (_instance != null) return _instance;
            _instance = FindAnyObjectByType<EstadisticasJugador>(FindObjectsInactive.Include);
            if (_instance == null)
            {
                var go = new GameObject("EstadisticasJugador");
                _instance = go.AddComponent<EstadisticasJugador>();
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            if (_instance == this) Escuchar();
        }

        private void OnDisable()
        {
            if (_instance == this) DejarDeEscuchar();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                DejarDeEscuchar();
                _instance = null;
            }
        }

        public static void Escuchar()
        {
            if (_escuchando) return;
            _escuchando = true;
            EconomyManager.OnCoinsEarned -= HandleCoinsEarned;
            EconomyManager.OnCoinsEarned += HandleCoinsEarned;
            EconomyManager.OnCoinsSpent -= HandleCoinsSpent;
            EconomyManager.OnCoinsSpent += HandleCoinsSpent;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnDishReady -= HandleDishReady;
            GameEvents.OnDishReady += HandleDishReady;
        }

        public static void DejarDeEscuchar()
        {
            if (!_escuchando) return;
            _escuchando = false;
            EconomyManager.OnCoinsEarned -= HandleCoinsEarned;
            EconomyManager.OnCoinsSpent -= HandleCoinsSpent;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnDishReady -= HandleDishReady;
            _clientesVistos.Clear();
        }

        private static SaveData CurrentSave
        {
            get
            {
                var mgr = SaveManager.ExistingInstance ?? SaveManager.Instance;
                return mgr != null ? mgr.CurrentSave : null;
            }
        }

        private static void HandleCoinsEarned(int amount, CoinSource source)
        {
            if (amount <= 0) return;
            // Ventas, propinas y premios cuentan; reembolsos y ventas de muebles no.
            if (source == CoinSource.Reembolso || source == CoinSource.VentaMueble) return;
            var save = CurrentSave;
            if (save == null) return;
            save.totalMoneyEarned = SafeAddLong(save.totalMoneyEarned, amount);
        }

        private static void HandleCoinsSpent(int amount, CoinSpendSource source)
        {
            if (amount <= 0) return;
            // Devolución de capital CTM no cuenta como gasto (TarjetaCtm registra solo comisión/recargos).
            if (source == CoinSpendSource.DevolucionPrestamo) return;
            RegistrarGasto(amount);
        }

        /// <summary>Registra un gasto directo (p. ej. cuentas con débito o comisiones/recargos de CTM).</summary>
        public static void RegistrarGasto(long monto)
        {
            if (monto <= 0) return;
            var save = CurrentSave;
            if (save == null) return;
            save.totalMoneySpent = SafeAddLong(save.totalMoneySpent, monto);
        }

        /// <summary>Registra un ingreso directo sin pasar por caja (p. ej. ganancia de ahorro a plazo).</summary>
        public static void RegistrarIngreso(long monto)
        {
            if (monto <= 0) return;
            var save = CurrentSave;
            if (save == null) return;
            save.totalMoneyEarned = SafeAddLong(save.totalMoneyEarned, monto);
        }

        private static void HandleCustomerServed(object customer, bool satisfied)
        {
            if (!satisfied) return;
            if (customer is CustomerController cc && !string.IsNullOrEmpty(cc.CustomerSessionId))
            {
                if (_clientesVistos.Count > 2048) _clientesVistos.Clear();
                if (!_clientesVistos.Add(cc.CustomerSessionId)) return;
            }
            var save = CurrentSave;
            if (save == null) return;
            if (save.customersServedStats < int.MaxValue) save.customersServedStats++;
        }

        private static void HandleDishReady(object dishInstance)
        {
            var save = CurrentSave;
            if (save == null) return;
            if (dishInstance is VillaDelChef.Cooking.DishInstance plato)
            {
                if (plato.contadoEnEstadisticas) return;
                plato.contadoEnEstadisticas = true;
            }
            if (save.dishesCookedTotal < int.MaxValue) save.dishesCookedTotal++;
        }

        /// <summary>Registra un resultado terminado contra la máquina (nunca por abandono).</summary>
        public static void RegistrarResultadoVsMaquina(bool empate, bool gane)
        {
            var save = CurrentSave;
            if (save == null) return;
            if (empate)
            {
                if (save.vsCpuDraws < int.MaxValue) save.vsCpuDraws++;
            }
            else if (gane)
            {
                if (save.vsCpuWins < int.MaxValue) save.vsCpuWins++;
            }
            else
            {
                if (save.vsCpuLosses < int.MaxValue) save.vsCpuLosses++;
            }
            var mgr = SaveManager.ExistingInstance ?? SaveManager.Instance;
            if (mgr != null) mgr.MarkDirty();
        }

        private void Update()
        {
            string scene = SceneManager.GetActiveScene().name;
            bool enRestaurante = string.Equals(scene, RestaurantSceneName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(scene, RestaurantSceneAltName, StringComparison.OrdinalIgnoreCase);
            bool enPausa = PauseMenuUI.IsPaused || Time.timeScale <= 0f;
            bool juegoAlFrente = Application.isFocused && !_enPausaApp;
            TickTiempo(Time.unscaledDeltaTime, enRestaurante, enPausa, juegoAlFrente);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            _enPausaApp = pauseStatus;
            if (!pauseStatus)
            {
                EstadisticasClient.ExistingInstance?.NotificarReanudacionDesdePausa();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) _enPausaApp = false;
        }

        /// <summary>
        /// Suma tiempo solo con partida abierta en el restaurante, sin pausa y con el juego al frente.
        /// Anota al guardado cada 30 segundos sin guardar en disco cada cuadro.
        /// </summary>
        public void TickTiempo(float deltaSeconds, bool enRestaurante, bool enPausa, bool juegoAlFrente)
        {
            if (deltaSeconds <= 0f || !enRestaurante || enPausa || !juegoAlFrente) return;
            var save = CurrentSave;
            if (save == null) return;

            _fraccionSegundos += deltaSeconds;
            int enteros = Mathf.FloorToInt(_fraccionSegundos);
            if (enteros > 0)
            {
                _fraccionSegundos -= enteros;
                save.playSeconds = SafeAddLong(save.playSeconds, enteros);
            }

            _segundosSinGuardar += deltaSeconds;
            if (_segundosSinGuardar >= IntervaloGuardadoSegundos)
            {
                _segundosSinGuardar = 0f;
                var mgr = SaveManager.ExistingInstance ?? SaveManager.Instance;
                if (mgr != null)
                {
                    mgr.MarkDirty();
                    mgr.RequestSaveSoon("estadisticas");
                }
            }
        }

        private static long SafeAddLong(long current, long delta)
        {
            if (delta <= 0) return current;
            return delta > long.MaxValue - current ? long.MaxValue : current + delta;
        }
    }
}
