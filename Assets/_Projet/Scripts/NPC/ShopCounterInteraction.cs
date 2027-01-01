using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Interacción al tocar el mostrador principal
    /// </summary>
    public class ShopCounterInteraction : MonoBehaviour, IInteractable
    {
        public ShopInteriorController controller;
        public string InteractionPrompt => "🏪 Atender en Mostrador\n[Tocar para Comprar]";
        public bool CanInteract => true;

        public void Interact()
        {
            if (controller != null) controller.OpenTrade();
        }
    }
}
