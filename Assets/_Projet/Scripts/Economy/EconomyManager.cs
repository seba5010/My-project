using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Origen de las monedas para controlar qué tipos de ingresos cuentan para las misiones EarnCoins.
    /// </summary>
    public enum CoinSource
    {
        /// <summary>Ventas normales de platos o ingredientes.</summary>
        Venta,
        /// <summary>Propinas dejadas por comensales satisfechos.</summary>
        Propina,
        /// <summary>Recompensas de misión completada.</summary>
        Recompensa,
        /// <summary>Cualquier otro origen (cuenta para EarnCoins, comportamiento histórico).</summary>
        Otro,
        /// <summary>Devolución de dinero por una compra revertida (no cuenta para EarnCoins).</summary>
        Reembolso,
        /// <summary>Venta de un mueble o estación ya instalada (no cuenta como ingreso ganado para EarnCoins).</summary>
        VentaMueble
    }

    /// <summary>
    /// Origen de un gasto de monedas para auditoría y eventos de consumo (VDC-L6-04B).
    /// </summary>
    public enum CoinSpendSource
    {
        Otro = 0,
        Compra = 1,
        Construccion = 2,
        Viaje = 3,
        Siembra = 4,
        Mejora = 5,
        DevolucionPrestamo = 6
    }

    public class EconomyManager : MonoBehaviour
    {
        private static EconomyManager _instance;
        public static EconomyManager Instance
        {
            get
            {
                if (_instance == null) _instance = UnityEngine.Object.FindAnyObjectByType<EconomyManager>();
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Currencies")]
        [SerializeField] private int coins = ChileEconomyPrices.InitialWorkingCapital;
        [SerializeField] private int reputation = 10;

        [Header("Contabilidad de Ingresos (Desglose para Balance y Auditoria)")]
        [SerializeField] private long totalDishSales = 0;
        [SerializeField] private long totalRegularTips = 0;
        [SerializeField] private long totalMusicTips = 0;
        [SerializeField] private long totalOtherBonuses = 0;

        [Header("Contabilidad de Gastos (VDC-L6-04B)")]
        [SerializeField] private CoinSpendSource lastSpendSource = CoinSpendSource.Otro;
        [SerializeField] private int lastSpendAmount = 0;

        public int Coins => coins;
        public int Reputation => reputation;

        public long TotalDishSales => totalDishSales;
        public long TotalRegularTips => totalRegularTips;
        public long TotalMusicTips => totalMusicTips;
        public long TotalOtherBonuses => totalOtherBonuses;

        public string FormattedCoins => ChileanCurrency.Format(coins);
        public string FormattedCoinsCompact => ChileanCurrency.FormatCompact(coins);

        /// <summary>Origen del último gasto con origen registrado (VDC-L6-04B).</summary>
        public CoinSpendSource LastSpendSource => lastSpendSource;

        /// <summary>Monto del último gasto con origen registrado en CLP (VDC-L6-04B).</summary>
        public int LastSpendAmount => lastSpendAmount;

        /// <summary>
        /// VDC-L3-03-DATA: monedas efectivamente acreditadas junto a su origen (Venta, Propina, ...).
        /// Se emite además de <see cref="GameEvents.OnCoinsChanged"/> (que solo transporta el saldo)
        /// para que el desglose diario no tenga que inferir el origen del ingreso.
        /// </summary>
        public static event System.Action<int, CoinSource> OnCoinsEarned;

        /// <summary>
        /// VDC-L6-04B: monedas efectivamente descontadas junto a su origen de gasto.
        /// Se emite solo tras un consumo exitoso y se invoca de forma resiliente (R34).
        /// </summary>
        public static event System.Action<int, CoinSpendSource> OnCoinsSpent;

        private SaveManager boundSaveManager;

        private static void RaiseCoinsEarned(int amount, CoinSource source)
        {
            if (amount <= 0) return;

            System.Action<int, CoinSource> handlers = OnCoinsEarned;
            if (handlers == null) return;

            // R34: un suscriptor roto o destruido no debe interrumpir el cobro ni la cadena de eventos.
            System.Delegate[] listeners = handlers.GetInvocationList();
            for (int i = 0; i < listeners.Length; i++)
            {
                System.Delegate listener = listeners[i];
                if (listener == null) continue;
                try
                {
                    if (listener.Target is UnityEngine.Object unityObj && unityObj == null)
                    {
                        continue;
                    }
                    ((System.Action<int, CoinSource>)listener)(amount, source);
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private static void RaiseCoinsSpent(int amount, CoinSpendSource source)
        {
            if (amount <= 0) return;

            System.Action<int, CoinSpendSource> handlers = OnCoinsSpent;
            if (handlers == null) return;

            // R34: un suscriptor roto o destruido no debe interrumpir el gasto ni la cadena de eventos.
            System.Delegate[] listeners = handlers.GetInvocationList();
            for (int i = 0; i < listeners.Length; i++)
            {
                System.Delegate listener = listeners[i];
                if (listener == null) continue;
                try
                {
                    if (listener.Target is UnityEngine.Object unityObj && unityObj == null)
                    {
                        continue;
                    }
                    ((System.Action<int, CoinSpendSource>)listener)(amount, source);
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private void Awake()
        {
            // Usar el campo privado: el getter de Instance hace FindAnyObjectByType
            // y puede asignar este mismo componente antes de que Awake se ejecute.
            // Eso hacía que el manager se considerara duplicado y destruyera
            // el GameObject compartido "--- GAME SYSTEMS ---".
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            if (_instance == this) BindSaveManager();
        }

        private void OnDisable()
        {
            UnbindSaveManager();
        }

        private void OnDestroy()
        {
            UnbindSaveManager();
            if (_instance == this) _instance = null;
        }

        private void Start()
        {
            BindSaveManager();
            // Al recargar una escena el manager se recrea y debe hidratar la billetera desde el save,
            // pero sin borrar los contadores del día en curso ni la contabilidad de la sesión.
            ApplySaveData(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null, resetDaySession: false);
        }

        private void BindSaveManager()
        {
            SaveManager manager = SaveManager.ExistingInstance ?? SaveManager.Instance;
            if (boundSaveManager == manager) return;
            UnbindSaveManager();
            boundSaveManager = manager;
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame += HandleSaveLoaded;
            }
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleSaveLoaded;
                boundSaveManager = null;
            }
        }

        private void HandleSaveLoaded(SaveData save)
        {
            LoadFromSaveData(save);
        }

        private void LoadFromSaveData(SaveData save)
        {
            ApplySaveData(save, resetDaySession: true);
        }

        private void ApplySaveData(SaveData save, bool resetDaySession)
        {
            if (save != null)
            {
                coins = Mathf.Max(0, save.coins);
                reputation = Mathf.Max(0, save.reputation);
            }
            if (resetDaySession)
            {
                ResetAccounting();
                VillaDelChef.Managers.DayStatsTracker.Reset();
            }
            lastSpendSource = CoinSpendSource.Otro;
            lastSpendAmount = 0;
            GameEvents.TriggerCoinsChanged(coins);
            GameEvents.TriggerReputationChanged(reputation);
        }

        public bool HasCoins(int amount)
        {
            return coins >= amount;
        }

        public void AddCoins(int amount, CoinSource source = CoinSource.Otro)
        {
            CreditCoins(amount, source, broadcastEarned: true);
        }

        private void CreditCoins(int amount, CoinSource source, bool broadcastEarned)
        {
            if (amount <= 0) return;
            // El CLP utiliza valores grandes: nunca desbordar int y crear saldo negativo.
            int previousCoins = coins;
            coins = amount > int.MaxValue - coins ? int.MaxValue : coins + amount;
            int credited = coins - previousCoins;
            if (credited <= 0) return;

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.coins = coins;
            }
            GameEvents.TriggerCoinsChanged(coins);
            if (broadcastEarned) RaiseCoinsEarned(credited, source);

            // L2-03b: recompensas de misión, reembolsos y ventas de muebles no son ingresos ganados.
            if (credited > 0 && source != CoinSource.Recompensa && source != CoinSource.Reembolso && source != CoinSource.VentaMueble)
            {
                GameEvents.TriggerQuestProgressMade(ScriptableObjects.QuestType.EarnCoins, "", credited);
            }
        }

        /// <summary>
        /// Registra contablemente el desglose de ingresos de un servicio o propina (venta, propina normal, propina musical, otros)
        /// y acredita el total neto consolidado a la billetera en una única operación segura sin desbordamiento.
        /// </summary>
        public void RecordServiceIncome(int dishSale, int regularTip, int musicTip, int otherBonuses, string source = "")
        {
            // Asignar solo el crédito disponible en el orden del desglose, antes de emitir eventos.
            int capacity = int.MaxValue - coins;
            dishSale = Mathf.Clamp(dishSale, 0, capacity);
            regularTip = Mathf.Clamp(regularTip, 0, capacity - dishSale);
            musicTip = Mathf.Clamp(musicTip, 0, capacity - dishSale - regularTip);
            otherBonuses = Mathf.Clamp(otherBonuses, 0, capacity - dishSale - regularTip - musicTip);

            totalDishSales += dishSale;
            totalRegularTips += regularTip;
            totalMusicTips += musicTip;
            totalOtherBonuses += otherBonuses;

            // La suma cabe en int. Solo este abono se desglosa en lugar de emitir el total.
            int totalAmount = dishSale + regularTip + musicTip + otherBonuses;
            CreditCoins(totalAmount, CoinSource.Otro, broadcastEarned: false);

            RaiseCoinsEarned(dishSale, CoinSource.Venta);
            RaiseCoinsEarned(regularTip + musicTip, CoinSource.Propina);
            RaiseCoinsEarned(otherBonuses, CoinSource.Otro);
        }

        /// <summary>
        /// Registra un servicio cuyo dinero todavía no llega a la caja (efectivo por cobrar o tarjeta):
        /// contabilidad, estadísticas del día y misiones avanzan ahora; el saldo cambia recién en
        /// <see cref="SettleDeferredIncome"/>. Devuelve el total registrado.
        /// </summary>
        public int RecordDeferredServiceIncome(int dishSale, int regularTip, int musicTip, int otherBonuses)
        {
            dishSale = Mathf.Max(0, dishSale);
            regularTip = Mathf.Clamp(regularTip, 0, int.MaxValue - dishSale);
            musicTip = Mathf.Clamp(musicTip, 0, int.MaxValue - dishSale - regularTip);
            otherBonuses = Mathf.Clamp(otherBonuses, 0, int.MaxValue - dishSale - regularTip - musicTip);
            totalDishSales += dishSale;
            totalRegularTips += regularTip;
            totalMusicTips += musicTip;
            totalOtherBonuses += otherBonuses;

            int total = dishSale + regularTip + musicTip + otherBonuses;
            RaiseCoinsEarned(dishSale, CoinSource.Venta);
            RaiseCoinsEarned(regularTip + musicTip, CoinSource.Propina);
            RaiseCoinsEarned(otherBonuses, CoinSource.Otro);
            if (total > 0)
                GameEvents.TriggerQuestProgressMade(ScriptableObjects.QuestType.EarnCoins, "", total);
            return total;
        }

        /// <summary>Acredita dinero ya contabilizado, sin contarlo dos veces en el día ni en misiones.</summary>
        public void SettleDeferredIncome(int amount)
        {
            CreditCoins(amount, CoinSource.Reembolso, broadcastEarned: false);
        }

        /// <summary>
        /// Reinicia los acumuladores contables de desglose (útil para pruebas unitarias y balance).
        /// </summary>
        public void ResetAccounting()
        {
            totalDishSales = 0;
            totalRegularTips = 0;
            totalMusicTips = 0;
            totalOtherBonuses = 0;
        }

        public bool SpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (coins < amount) return false;

            coins -= amount;
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.coins = coins;
            }
            GameEvents.TriggerCoinsChanged(coins);
            return true;
        }

        /// <summary>
        /// Descuenta <paramref name="amount"/> CLP si hay saldo suficiente y registra el
        /// <paramref name="source"/> del gasto para auditoría (VDC-L6-04B).
        /// </summary>
        public bool SpendCoins(int amount, CoinSpendSource source)
        {
            if (amount <= 0) return true;
            if (!SpendCoins(amount)) return false;

            lastSpendSource = source;
            lastSpendAmount = amount;
            RaiseCoinsSpent(amount, source);
            return true;
        }

        /// <summary>
        /// Restaura un saldo capturado por una transacción o auditoría sin publicar
        /// progreso de misión. AddCoins no sirve para rollback porque EarnCoins puede
        /// completar misiones y alterar nuevamente el saldo durante la compensación.
        /// </summary>
        public void RestoreCoinsSnapshot(int snapshotCoins)
        {
            coins = Mathf.Max(0, snapshotCoins);
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.coins = coins;
            }
            GameEvents.TriggerCoinsChanged(coins);
        }

        /// <summary>
        /// Restaura la reputación y reinicia contadores contables en memoria (ej. al iniciar partida nueva).
        /// </summary>
        public void RestoreReputationSnapshot(int snapshotReputation)
        {
            reputation = Mathf.Max(0, snapshotReputation);
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.reputation = reputation;
            }
            ResetAccounting();
            VillaDelChef.Managers.DayStatsTracker.Reset();
            lastSpendSource = CoinSpendSource.Otro;
            lastSpendAmount = 0;
            GameEvents.TriggerReputationChanged(reputation);
        }

        public void AddExperience(int amount)
        {
            if (Progression.ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null) progressionManagerRef.AddExperience(amount);
        }

        public void ModifyReputation(int delta)
        {
            reputation = Mathf.Max(0, reputation + delta);
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.reputation = reputation;
            }
            GameEvents.TriggerReputationChanged(reputation);
        }
    }
}
