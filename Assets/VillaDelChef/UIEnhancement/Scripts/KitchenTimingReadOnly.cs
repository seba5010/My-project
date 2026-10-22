using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UIEnhancement
{
    /// <summary>Funciones de observación sin nuevos relojes ni escrituras en los sistemas.</summary>
    public static class KitchenTimingReadOnly
    {
        public static float RemainingCook(CookingStation station)
        {
            if (station == null || station.State != StationState.Cooking) return 0f;
            return Mathf.Max(0f, station.Duration - station.Elapsed);
        }
        public static float CookRatio(CookingStation station)
        {
            if (station == null) return 0f;
            return station.Duration > 0f ? Mathf.Clamp01(station.Elapsed / station.Duration) : 0f;
        }
        public static float PatienceRatio(CustomerController customer)
        {
            if (customer == null) return 0f;
            return customer.maxPatience > 0f ? Mathf.Clamp01(customer.currentPatience / customer.maxPatience) : 0f;
        }
        // Aviso estimativo. NO cambia duración de recetas, paciencia ni prioridad.
        public static bool MayBeLate(CustomerController customer, float remainingCookSeconds, float estimatedTravelAndServiceSeconds = 18f)
        {
            if (customer == null) return false;
            return customer.currentPatience < Mathf.Max(0f, remainingCookSeconds) + Mathf.Max(0f, estimatedTravelAndServiceSeconds);
        }
    }
}
