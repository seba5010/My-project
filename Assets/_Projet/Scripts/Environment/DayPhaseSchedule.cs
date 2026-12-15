using UnityEngine;
using VillaDelChef.Managers;

namespace VillaDelChef.Environment
{
    public enum DayPhase
    {
        Dawn,
        Day,
        Sunset,
        Night,
        DeepNight
    }

    /// <summary>
    /// Tabla canónica única del ciclo día/tarde/noche de Vicuña.
    /// Todos los controladores horarios consultan esta clase para evitar
    /// desajustes entre ventanas, faroles, puestos y la atmósfera global.
    /// </summary>
    public static class DayPhaseSchedule
    {
        public const float DawnStart = 5f;          // 05:00
        public const float DayStart = 8.5f;         // 08:30
        public const float SunsetStart = 18f;       // 18:00
        public const float NightStart = 20.5f;      // 20:30
        public const float DeepNightStart = 23.5f;  // 23:30
        public const float ShopsOpen = 6f;          // 06:00
        public const float ShopsClose = 20.5f;      // 20:30

        public static DayPhase GetPhase(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);

            if (hour >= DawnStart && hour < DayStart) return DayPhase.Dawn;
            if (hour >= DayStart && hour < SunsetStart) return DayPhase.Day;
            if (hour >= SunsetStart && hour < NightStart) return DayPhase.Sunset;
            if (hour >= NightStart && hour < DeepNightStart) return DayPhase.Night;
            return DayPhase.DeepNight;
        }

        public static bool IsShopOpen(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            return hour >= ShopsOpen && hour < ShopsClose;
        }

        public static bool AreLightsOn(float hour)
        {
            DayPhase phase = GetPhase(hour);
            return phase == DayPhase.Night || phase == DayPhase.DeepNight;
        }

        public static float GetPatienceDecayMultiplier(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);

            if (hour >= 12f && hour < 15f) return 1.15f;
            if (hour >= 19.5f && hour < 22f) return 1.10f;
            if (hour >= 15f && hour < 18f) return 0.90f;
            return 1.0f;
        }

        public static float GetCurrentHour()
        {
            if (WorldClockManager.Instance != null)
            {
                return WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;
            }
            return 12f;
        }
    }
}
