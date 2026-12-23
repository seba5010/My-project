using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Persistencia diaria de los props funcionales de cocina (plantas, etc.).
    /// Se guarda en PlayerPrefs con una clave por prop, NUNCA en SaveData.cs:
    /// el guardado principal del restaurante queda intacto.
    ///
    /// Cada prop almacena el número de día de juego en que fue usado por última vez.
    /// Si el día guardado es mayor que el día actual (partida nueva o save anterior),
    /// se considera estado viejo y no bloquea el uso.
    /// </summary>
    public static class KitchenPropDailyState
    {
        public const string KeyPrefix = "VDC_KitchenProp_";

        /// <summary>Día de juego vigente (reloj del mundo; respaldo en el save, solo lectura).</summary>
        public static int CurrentDay => ResolveCurrentDay();

        public static int ResolveCurrentDay()
        {
            if (WorldClockManager.Instance != null) return Mathf.Max(1, WorldClockManager.Instance.DayOfPlaythrough);
            var manager = SaveManager.ExistingInstance;
            SaveData save = manager != null ? manager.CurrentSave : null;
            if (save != null) return Mathf.Max(1, save.currentDay);
            return 1;
        }

        public static string DayKey(string propID) => $"{KeyPrefix}{propID}_Day";

        /// <summary>¿El prop ya fue usado hoy? Un día guardado mayor al actual no cuenta.</summary>
        public static bool IsMarkedToday(string propID, int day)
        {
            if (string.IsNullOrEmpty(propID)) return false;
            int stored = PlayerPrefs.GetInt(DayKey(propID), -1);
            return stored == day;
        }

        public static void MarkToday(string propID, int day)
        {
            if (string.IsNullOrEmpty(propID)) return;
            PlayerPrefs.SetInt(DayKey(propID), day);
            PlayerPrefs.Save();
        }

        public static void Clear(string propID)
        {
            if (string.IsNullOrEmpty(propID)) return;
            PlayerPrefs.DeleteKey(DayKey(propID));
            PlayerPrefs.Save();
        }
    }
}
