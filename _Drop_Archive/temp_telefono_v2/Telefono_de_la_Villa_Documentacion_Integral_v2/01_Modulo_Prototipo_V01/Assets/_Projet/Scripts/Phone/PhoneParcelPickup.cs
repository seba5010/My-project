using UnityEngine;
using VillaDelChef.Interaction;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Componente OPCIONAL para un buzon/paquete ilustrado en la escena.
    /// El prefab y arte deben asignarse manualmente, sin tocar sprites existentes.
    /// El jugador puede reclamar el primer paquete listo con IInteractable.
    /// </summary>
    public sealed class PhoneParcelPickup : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "Retirar paquete";
        public bool CanInteract => PhoneShopService.Instance != null && PhoneShopService.Instance.ReadyParcelCount() > 0;
        public void Interact()
        {
            if (PhoneShopService.Instance == null) return;
            bool ok = PhoneShopService.Instance.TryClaimFirstReady(out string message);
            if (ok) Debug.Log("[VillaPhone] " + message);
            else Debug.LogWarning("[VillaPhone] " + message);
        }
    }
}
