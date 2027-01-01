using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Disparador en la puerta de salida para regresar a la villa exterior
    /// </summary>
    public class ShopExitDoorTrigger : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "🚪 Salir a la Villa\n[Tocar]";
        public bool CanInteract => true;

        public void Interact()
        {
            if (VendorUI.Instance is var vendorUIRef && vendorUIRef != null) vendorUIRef.Close();
            if (MarketUI.Instance is var marketUIRef && marketUIRef != null) marketUIRef.Close();
            ShopTransitionManager.ExitShop();
        }

        private void OnTriggerEnter2D(Collider2D col)
        {
            if (col != null && col.CompareTag("Player"))
            {
                Interact();
            }
        }
    }
}
