using UnityEngine;
using VillaDelChef.Interaction;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Punto de entrada físico en la puerta de cada tienda comercial de la villa.
    /// Permite al jugador interactuar o caminar hacia la puerta para entrar a la escena interior de la tienda.
    /// </summary>
    public class ShopDoorTrigger : MonoBehaviour, IInteractable
    {
        [Header("Shop Identity")]
        public string shopID = "shop_elena";
        public string shopName = "Puesto Agrícola de Elena";
        public string npcID = "npc_elena";

        [Header("Interaction Settings")]
        public string InteractionPrompt => $"🚪 Entrar a {shopName}\n[Tocar]";
        public bool CanInteract => true;

        public void Interact()
        {
            Vector3 returnPos = transform.position + new Vector3(0f, -1.2f, 0f);
            ShopTransitionManager.EnterShop(shopID, shopName, npcID, returnPos);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision != null && collision.CompareTag("Player"))
            {
                Interact();
            }
        }
    }
}
