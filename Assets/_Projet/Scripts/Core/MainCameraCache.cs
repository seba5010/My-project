using UnityEngine;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Cached lookup for Camera.main to avoid per-frame FindGameObjectsWithTag allocations
    /// across particle managers, input handlers, and world indicators.
    /// </summary>
    public static class MainCameraCache
    {
        private static Camera _cached;

        public static Camera Get()
        {
            if (_cached != null && _cached.isActiveAndEnabled && _cached.CompareTag("MainCamera"))
            {
                return _cached;
            }

            _cached = Camera.main;
            return _cached;
        }

        public static void Invalidate()
        {
            _cached = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomain()
        {
            _cached = null;
        }
    }
}
