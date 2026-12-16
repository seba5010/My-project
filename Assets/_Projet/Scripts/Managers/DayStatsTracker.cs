using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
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

        /// <summary>Eventos de progreso de misión registrados durante el día.</summary>
        public static int QuestsProgressed { get; private set; }

        private static bool initialized;
        private static RestaurantOperatingManager attachedOperatingManager;
        private static RestaurantOperatingState lastObservedPhase = RestaurantOperatingState.Closed;
        private static bool hasObservedPhase;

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
            lastObservedPhase = attachedOperatingManager.State;
            hasObservedPhase = true;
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
            int questsProgressed)
        {
            var entry = new DayHistoryEntry
            {
                day = Mathf.Max(1, dayNumber),
                income = Mathf.Max(0, income),
                customers = Mathf.Max(0, customersServed),
                tips = Mathf.Max(0, tips),
                miracles = Mathf.Max(0, miraclesUsed),
                quests = Mathf.Max(0, questsProgressed)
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
                QuestsProgressed);
        }

        /// <summary>Limpia el historial guardado en <c>PlayerPrefs</c> (útil para pruebas).</summary>
        public static void ClearDayHistory()
        {
            PlayerPrefs.DeleteKey(DayHistoryPrefsKey);
            PlayerPrefs.Save();
        }

        private static void HandleCustomerServed(object customer, bool satisfied)
        {
            CustomersServed++;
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
            bool wasActiveService = hasObservedPhase &&
                (lastObservedPhase == RestaurantOperatingState.Open ||
                 lastObservedPhase == RestaurantOperatingState.Closing);

            lastObservedPhase = phase;
            hasObservedPhase = true;

            if (phase == RestaurantOperatingState.Open)
            {
                Reset();
            }
            else if (phase == RestaurantOperatingState.Closed && wasActiveService)
            {
                RecordCurrentDayToHistory();
            }
        }
    }
}
