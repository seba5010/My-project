using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// VDC-L3-03-DATA: contadores del día de servicio usados por el resumen de cierre (L3-03).
    /// Clase estática pura: no persiste nada en <c>SaveData</c> ni escribe el savegame.
    /// </summary>
    public static class DayStatsTracker
    {
        /// <summary>Monedas ganadas con origen <see cref="CoinSource.Venta"/>.</summary>
        public static int Income { get; private set; }

        /// <summary>Comensales atendidos en el día.</summary>
        public static int CustomersServed { get; private set; }

        /// <summary>Monedas ganadas con origen <see cref="CoinSource.Propina"/>.</summary>
        public static int Tips { get; private set; }

        /// <summary>Milagros activados durante el día.</summary>
        public static int MiraclesUsed { get; private set; }

        /// <summary>Eventos de progreso de misión registrados durante el día.</summary>
        public static int QuestsProgressed { get; private set; }

        private static bool initialized;
        private static RestaurantOperatingManager attachedOperatingManager;

        /// <summary>
        /// Suscribe los contadores una única vez (flag <c>initialized</c>) y engancha
        /// el controlador de apertura para reiniciar el día.
        /// </summary>
        public static void Initialize()
        {
            AttachOperatingManager(RestaurantOperatingManager.Instance);

            if (initialized) return;
            initialized = true;

            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnQuestProgressMade += HandleQuestProgressMade;
            MiracleManager.OnMiracleActivated += HandleMiracleActivated;
            EconomyManager.OnCoinsEarned += HandleCoinsEarned;
        }

        /// <summary>Pone todos los contadores del día en cero.</summary>
        public static void Reset()
        {
            Income = 0;
            CustomersServed = 0;
            Tips = 0;
            MiraclesUsed = 0;
            QuestsProgressed = 0;
        }

        /// <summary>
        /// Vincula el controlador de apertura del restaurante. Idempotente: si ya es el mismo
        /// no vuelve a suscribirse, y si cambia (otra escena, otro manager) se desuscribe el anterior.
        /// </summary>
        public static void AttachOperatingManager(RestaurantOperatingManager manager)
        {
            if (manager == null || manager == attachedOperatingManager) return;

            DetachOperatingManager();
            attachedOperatingManager = manager;
            attachedOperatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
        }

        /// <summary>Desuscribe el controlador de apertura actual (se conserva la API para pruebas y recargas).</summary>
        public static void DetachOperatingManager()
        {
            if (attachedOperatingManager == null)
            {
                attachedOperatingManager = null;
                return;
            }

            attachedOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
            attachedOperatingManager = null;
        }

        private static void HandleCustomerServed(object customer, bool satisfied)
        {
            CustomersServed++;
        }

        private static void HandleQuestProgressMade(QuestType type, string targetID, int amount)
        {
            QuestsProgressed++;
        }

        private static void HandleMiracleActivated(MiracleSO miracle)
        {
            MiraclesUsed++;
        }

        private static void HandleCoinsEarned(int amount, CoinSource source)
        {
            if (amount <= 0) return;

            switch (source)
            {
                case CoinSource.Venta:
                    Income += amount;
                    break;
                case CoinSource.Propina:
                    Tips += amount;
                    break;
            }
        }

        private static void HandleOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            if (phase == RestaurantOperatingState.Open) Reset();
        }
    }
}
