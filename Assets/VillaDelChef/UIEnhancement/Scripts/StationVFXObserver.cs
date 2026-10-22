using UnityEngine;
using VillaDelChef.Cooking;

namespace VillaDelChef.UIEnhancement
{
    /// <summary>Opcional en el mueble: VFX 100% visuales, por estado real.</summary>
    [DisallowMultipleComponent]
    public sealed class StationVFXObserver : MonoBehaviour
    {
        [Header("Objetos de partículas o sprites. Todos opcionales")]
        public GameObject preparingVFX;
        public GameObject cookingVFX;
        public GameObject readyVFX;
        public GameObject burntVFX;
        public GameObject cleaningVFX;
        private CookingStation cook;
        private ApplianceWorkstation appliance;
        private StationState previous = (StationState)(-999);

        private void Awake()
        {
            cook = GetComponent<CookingStation>();
            appliance = GetComponent<ApplianceWorkstation>();
        }
        public void RefreshVFX()
        {
            if (cook == null) cook = GetComponent<CookingStation>();
            if (appliance == null) appliance = GetComponent<ApplianceWorkstation>();
            if (cook == null && appliance == null) return;
            StationState actual = cook != null ? cook.State : appliance.State;
            if (actual == previous) return;
            previous = actual;
            Active(preparingVFX, actual == StationState.Preparing);
            Active(cookingVFX, actual == StationState.Cooking);
            Active(readyVFX, actual == StationState.DishReady);
            Active(burntVFX, actual == StationState.Burnt);
            Active(cleaningVFX, actual == StationState.Cleaning);
        }

        private void LateUpdate()
        {
            RefreshVFX();
        }
        private static void Active(GameObject go, bool value)
        {
            if (go != null && go.activeSelf != value) go.SetActive(value);
        }
    }
}
