using System.Runtime.CompilerServices;
using UnityEngine;

namespace VillaDelChef.Cooking
{
    // Shared by runtime, restore and editor checks. Seconds are gameplay seconds.
    public static class CookingRules
    {
        // Una lista reconstruida en esta sesión ya contiene el avance offline.
        // La deserialización crea listas nuevas. No consumir el tiempo global:
        // las otras estaciones y los otros sistemas también lo necesitan.
        private static readonly ConditionalWeakTable<object, object> liveSnapshots =
            new ConditionalWeakTable<object, object>();

        internal static void MarkLiveSnapshot(object entries) => liveSnapshots.GetOrCreateValue(entries);

        internal static long OfflineForSnapshot(object entries)
        {
            if (entries == null || liveSnapshots.TryGetValue(entries, out _)) return 0;
            var manager = Save.SaveManager.Instance;
            return manager != null ? manager.OfflineSecondsElapsed : 0;
        }

        public static float GracePeriod(float cookSeconds, float configuredGrace)
            => configuredGrace > 0f ? configuredGrace : Mathf.Max(60f, cookSeconds * 2f);

        public static int MasteryStars(int completedBatches)
            => completedBatches >= 20 ? 3 : completedBatches >= 8 ? 2 : completedBatches >= 3 ? 1 : 0;

        public static int NextMasteryGoal(int batches)
            => batches < 3 ? 3 : batches < 8 ? 8 : 20;

        public static float EffectiveCookTime(float seconds, int stars)
            => Mathf.Max(0.1f, seconds * (1f - Mathf.Clamp(stars, 0, 3) * 0.05f));

        // Spill cooking overshoot into the ready window; never grant a fresh grace on load.
        public static float ReadyAgeAfterOffline(float cooked, float duration, float readyAge,
            bool wasCooking, float offlineSeconds)
            => wasCooking ? Mathf.Max(0f, cooked + offlineSeconds - duration)
                          : readyAge + Mathf.Max(0f, offlineSeconds);
    }
}
