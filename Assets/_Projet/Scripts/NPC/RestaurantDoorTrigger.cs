using UnityEngine;
using VillaDelChef.Interaction;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Puerta de entrada del edificio RestaurantFacade en 05_Vicuna.
    /// Al caminar sobre el trigger o interactuar, carga 02_Restaurant en la entrada interior
    /// y conserva la posición exterior frente a esta puerta para el regreso (R1 / R37).
    /// </summary>
    [DisallowMultipleComponent]
    public class RestaurantDoorTrigger : MonoBehaviour, IInteractable
    {
        [Header("Spawn & Return")]
        [Tooltip("Desplazamiento exterior frente a la puerta (fuera del trigger) donde reaparece el jugador al salir.")]
        public Vector3 exteriorReturnOffset = new Vector3(0f, -1.6f, 0f);

        [Tooltip("Posición de aparición dentro de 02_Restaurant frente a Entrance_DoubleDoors.")]
        public Vector3 restaurantInteriorSpawn = new Vector3(0f, 3.0f, 0f);

        [Header("Anti-Reentry")]
        [Tooltip("Breve gracia tras cargar la escena para evitar re-entrar inmediatamente si el jugador aparece cerca.")]
        [Min(0f)] public float entryGraceSeconds = 0.6f;

        private float enabledAtTime;

        public string InteractionPrompt => "Entrar al Restaurante\n[Tocar]";
        public bool CanInteract => !ShopTransitionManager.IsTransitioning;

        private void OnEnable()
        {
            enabledAtTime = Time.unscaledTime;
        }

        public Vector3 GetExteriorReturnPosition()
        {
            return transform.position + exteriorReturnOffset;
        }

        public void Interact()
        {
            EnterRestaurant();
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision == null || !collision.CompareTag("Player")) return;
            if (Time.unscaledTime - enabledAtTime < entryGraceSeconds) return;
            EnterRestaurant();
        }

        public bool EnterRestaurant()
        {
            if (ShopTransitionManager.IsTransitioning) return false;
            var saveMgr = VillaDelChef.Save.SaveManager.ExistingInstance;
            if (saveMgr != null && saveMgr.isSaveDirty)
            {
                saveMgr.SaveGame();
            }
            return ShopTransitionManager.EnterRestaurantFromVicuna(
                GetExteriorReturnPosition(),
                restaurantInteriorSpawn);
        }
    }
}
