using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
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

        public int Coins => coins;
        public int Reputation => reputation;

        public long TotalDishSales => totalDishSales;
        public long TotalRegularTips => totalRegularTips;
        public long TotalMusicTips => totalMusicTips;
        public long TotalOtherBonuses => totalOtherBonuses;

        public string FormattedCoins => ChileanCurrency.Format(coins);
        public string FormattedCoinsCompact => ChileanCurrency.FormatCompact(coins);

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

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Start()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                coins = SaveManager.Instance.CurrentSave.coins;
                reputation = SaveManager.Instance.CurrentSave.reputation;
            }
            GameEvents.TriggerCoinsChanged(coins);
            GameEvents.TriggerReputationChanged(reputation);
        }

        public bool HasCoins(int amount)
        {
            return coins >= amount;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            // El CLP utiliza valores grandes: nunca desbordar int y crear saldo negativo.
            coins = amount > int.MaxValue - coins ? int.MaxValue : coins + amount;
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.coins = coins;
            }
            GameEvents.TriggerCoinsChanged(coins);
            GameEvents.TriggerQuestProgressMade(ScriptableObjects.QuestType.EarnCoins, "", amount);
        }

        /// <summary>
        /// Registra contablemente el desglose de ingresos de un servicio o propina (venta, propina normal, propina musical, otros)
        /// y acredita el total neto consolidado a la billetera en una única operación segura sin desbordamiento.
        /// </summary>
        public void RecordServiceIncome(int dishSale, int regularTip, int musicTip, int otherBonuses, string source = "")
        {
            dishSale = Mathf.Max(0, dishSale);
            regularTip = Mathf.Max(0, regularTip);
            musicTip = Mathf.Max(0, musicTip);
            otherBonuses = Mathf.Max(0, otherBonuses);

            totalDishSales += dishSale;
            totalRegularTips += regularTip;
            totalMusicTips += musicTip;
            totalOtherBonuses += otherBonuses;

            // Prevenir desbordamiento al sumar componentes
            long sum = (long)dishSale + regularTip + musicTip + otherBonuses;
            int totalAmount = sum > int.MaxValue ? int.MaxValue : (int)sum;

            AddCoins(totalAmount);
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

        public void AddExperience(int amount)
        {
            Progression.ProgressionManager.Instance?.AddExperience(amount);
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
