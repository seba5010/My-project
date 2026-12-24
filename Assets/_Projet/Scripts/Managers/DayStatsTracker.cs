using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// VDC-L3-03-DATA: contadores del día de servicio usados por el resumen de cierre (L3-03)
    /// y la app "Mi día" del teléfono (VDC-PH-04).
    /// No persiste nada en <c>SaveData</c> ni escribe el savegame; el historial de los últimos
    /// 7 días se guarda en <c>PlayerPrefs</c> bajo la clave <see cref="DayHistoryPrefsKey"/>.
    /// </summary>
    public static class DayStatsTracker
    {
        public const string DayHistoryPrefsKey = "VDC_DayHistory";
        public const int MaxHistoryDays = 7;

        [Serializable]
        public struct DayHistoryEntry
        {
            public int day;
            public int income;
            public int customers;
            public int tips;
            public int miracles;
            public int quests;
            public int purchaseExpenses;
            public int angryCustomers;
        }

        [Serializable]
        private class DayHistoryContainer
        {
            public List<DayHistoryEntry> entries = new List<DayHistoryEntry>();
        }

        /// <summary>Monedas ganadas con origen <see cref="CoinSource.Venta"/>.</summary>
        public static int Income { get; private set; }

        /// <summary>Comensales atendidos en el día.</summary>
        public static int CustomersServed { get; private set; }

        /// <summary>Monedas ganadas con origen <see cref="CoinSource.Propina"/>.</summary>
        public static int Tips { get; private set; }

        /// <summary>Milagros activados durante el día.</summary>
        public static int MiraclesUsed { get; private set; }

        /// <summary>Monedas gastadas en compras con origen <see cref="CoinSpendSource.Compra"/>.</summary>
        public static int PurchaseExpenses { get; private set; }

        /// <summary>Comensales que se fueron enojados por agotarse su paciencia.</summary>
        public static int AngryCustomers { get; private set; }

        /// <summary>Eventos de progreso de misión registrados durante el día.</summary>
        public static int QuestsProgressed { get; private set; }

        private static bool initialized;
        private static RestaurantOperatingManager attachedOperatingManager;
        private static RestaurantOperatingState lastObservedPhase = RestaurantOperatingState.Closed;
        private static bool hasObservedPhase;
        private static bool hasOpenedInCurrentService;
        private static readonly HashSet<string> seenCustomerSessions = new HashSet<string>();

        /// <summary>
        /// Suscribe los contadores (idempotente) y engancha el controlador de apertura
        /// para reiniciar el día. Si ya estaba inicializado, re-suscribe para reparar
        /// suscripciones perdidas tras recargas sin duplicar handlers.
        /// </summary>
        public static void Initialize()
        {
            AttachOperatingManager(RestaurantOperatingManager.Instance);

            // Idempotente: desuscribir antes de suscribir evita duplicados y repara
            // suscripciones perdidas cuando initialized ya era true.
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnQuestProgressMade -= HandleQuestProgressMade;
            MiracleManager.OnMiracleActivated -= HandleMiracleActivated;
            EconomyManager.OnCoinsEarned -= HandleCoinsEarned;
            EconomyManager.OnCoinsSpent -= HandleCoinsSpent;

            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnQuestProgressMade += HandleQuestProgressMade;
            MiracleManager.OnMiracleActivated += HandleMiracleActivated;
            EconomyManager.OnCoinsEarned += HandleCoinsEarned;
            EconomyManager.OnCoinsSpent += HandleCoinsSpent;

            initialized = true;
        }

        /// <summary>Pone todos los contadores del día en cero.</summary>
        public static void Reset()
        {
            Income = 0;
            CustomersServed = 0;
            Tips = 0;
            MiraclesUsed = 0;
            QuestsProgressed = 0;
            PurchaseExpenses = 0;
            AngryCustomers = 0;
            seenCustomerSessions.Clear();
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
            lastObservedPhase = attachedOperatingManager.State;
            hasObservedPhase = true;
            hasOpenedInCurrentService = lastObservedPhase == RestaurantOperatingState.Open;
            attachedOperatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
        }

        /// <summary>Desuscribe el controlador de apertura actual (se conserva la API para pruebas y recargas).</summary>
        public static void DetachOperatingManager()
        {
            if (attachedOperatingManager != null)
            {
                attachedOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
                attachedOperatingManager = null;
            }
            hasObservedPhase = false;
            hasOpenedInCurrentService = false;
            lastObservedPhase = RestaurantOperatingState.Closed;
        }

        /// <summary>
        /// Carga el historial de los últimos 7 días cerrados desde <c>PlayerPrefs</c> (más reciente primero).
        /// </summary>
        public static List<DayHistoryEntry> LoadDayHistory()
        {
            string raw = PlayerPrefs.GetString(DayHistoryPrefsKey, string.Empty);
            if (string.IsNullOrWhiteSpace(raw))
                return new List<DayHistoryEntry>();

            try
            {
                DayHistoryContainer container = JsonUtility.FromJson<DayHistoryContainer>(raw);
                if (container == null || container.entries == null)
                    return new List<DayHistoryEntry>();

                if (container.entries.Count > MaxHistoryDays)
                {
                    container.entries.RemoveRange(MaxHistoryDays, container.entries.Count - MaxHistoryDays);
                }
                return container.entries;
            }
            catch
            {
                return new List<DayHistoryEntry>();
            }
        }

        /// <summary>
        /// Agrega una fila al historial de 7 días en <c>PlayerPrefs</c> (JSON compacto)
        /// conservando como máximo <see cref="MaxHistoryDays"/> entradas (más reciente primero).
        /// </summary>
        public static DayHistoryEntry RecordDayHistory(
            int dayNumber,
            int income,
            int customersServed,
            int tips,
            int miraclesUsed,
            int questsProgressed,
            int purchaseExpenses = 0,
            int angryCustomers = 0)
        {
            var entry = new DayHistoryEntry
            {
                day = Mathf.Max(1, dayNumber),
                income = Mathf.Max(0, income),
                customers = Mathf.Max(0, customersServed),
                tips = Mathf.Max(0, tips),
                miracles = Mathf.Max(0, miraclesUsed),
                quests = Mathf.Max(0, questsProgressed),
                purchaseExpenses = Mathf.Max(0, purchaseExpenses),
                angryCustomers = Mathf.Max(0, angryCustomers)
            };

            List<DayHistoryEntry> entries = LoadDayHistory();
            entries.Insert(0, entry);
            if (entries.Count > MaxHistoryDays)
            {
                entries.RemoveRange(MaxHistoryDays, entries.Count - MaxHistoryDays);
            }

            var container = new DayHistoryContainer { entries = entries };
            string json = JsonUtility.ToJson(container, false);
            PlayerPrefs.SetString(DayHistoryPrefsKey, json);
            PlayerPrefs.Save();
            return entry;
        }

        /// <summary>
        /// Registra en <c>PlayerPrefs</c> los contadores actuales del día.
        /// </summary>
        public static DayHistoryEntry RecordCurrentDayToHistory(int? dayOverride = null)
        {
            int dayNumber = dayOverride ?? (WorldClockManager.Instance != null
                ? Mathf.Max(1, (int)WorldClockManager.Instance.DayOfPlaythrough)
                : 1);

            return RecordDayHistory(
                dayNumber,
                Income,
                CustomersServed,
                Tips,
                MiraclesUsed,
                QuestsProgressed,
                PurchaseExpenses,
                AngryCustomers);
        }

        /// <summary>Limpia el historial guardado en <c>PlayerPrefs</c> (útil para pruebas).</summary>
        public static void ClearDayHistory()
        {
            PlayerPrefs.DeleteKey(DayHistoryPrefsKey);
            PlayerPrefs.Save();
        }

        private static void HandleCustomerServed(object customer, bool satisfied)
        {
            if (customer is CustomerController cc && !string.IsNullOrEmpty(cc.CustomerSessionId))
            {
                if (!seenCustomerSessions.Add(cc.CustomerSessionId)) return;
            }

            if (satisfied) CustomersServed++;
            else AngryCustomers++;
        }

        private static void HandleQuestProgressMade(QuestType type, string targetID, int amount)
        {
            // L4-12: "Misiones avanzadas" cuenta progreso real de misiones. Hay emisores genéricos
            // (p. ej. EconomyManager.AddCoins dispara EarnCoins en cada venta) que no avanzan nada
            // si no existe una misión activa de ese tipo; esos eventos no deben inflar el resumen.
            // Sin QuestManager no hay forma de verificarlo y se conserva el conteo directo.
            if (!AdvancesAnyActiveQuest(type, targetID)) return;
            QuestsProgressed++;
        }

        /// <summary>
        /// Indica si el evento de progreso corresponde a alguna misión aceptada y pendiente
        /// (mismo criterio de coincidencia que <c>QuestManager.HandleQuestProgress</c>).
        /// </summary>
        private static bool AdvancesAnyActiveQuest(QuestType type, string targetID)
        {
            QuestManager qm = QuestManager.Instance;
            if (qm == null || qm.activeQuests == null) return true;

            for (int i = 0; i < qm.activeQuests.Count; i++)
            {
                var q = qm.activeQuests[i];
                if (q == null || !q.isAccepted || q.isCompleted || q.questData == null) continue;
                if (q.questData.questType != type) continue;
                if (string.IsNullOrEmpty(q.questData.targetID) || q.questData.targetID == targetID) return true;
            }
            return false;
        }

        private static void HandleMiracleActivated(MiracleSO miracle)
        {
            MiraclesUsed++;
        }

        private static void HandleCoinsEarned(int amount, CoinSource source)
        {
            if (amount <= 0) return;

            if (source == CoinSource.Reembolso)
            {
                PurchaseExpenses = Mathf.Max(0, PurchaseExpenses - amount);
                return;
            }

            // L4-12: ventas de muebles no son ingresos ganados del servicio.
            if (source == CoinSource.VentaMueble) return;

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

        private static void HandleCoinsSpent(int amount, CoinSpendSource source)
        {
            if (amount <= 0 || source != CoinSpendSource.Compra) return;
            PurchaseExpenses += amount;
        }

        private static void HandleOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            RestaurantOperatingState previousPhase = lastObservedPhase;
            bool wasObserved = hasObservedPhase;
            bool wasActiveService = wasObserved &&
                (previousPhase == RestaurantOperatingState.Open ||
                 previousPhase == RestaurantOperatingState.Closing);

            lastObservedPhase = phase;
            hasObservedPhase = true;

            if (phase == RestaurantOperatingState.Open)
            {
                // Solo una apertura real (Opening -> Open) inicia un servicio nuevo.
                // RestaurantOperatingManager.Start() publica Open directamente al recargar una
                // escena con el restaurante ya abierto; ese caso no debe borrar el día en curso.
                if (wasObserved && previousPhase == RestaurantOperatingState.Opening)
                {
                    Reset();
                }
                hasOpenedInCurrentService = true;
            }
            else if (phase == RestaurantOperatingState.Closed && wasActiveService && hasOpenedInCurrentService)
            {
                hasOpenedInCurrentService = false;
                RecordCurrentDayToHistory();
            }
        }
    }
}
