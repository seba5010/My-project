using UnityEngine;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Segunda entrada de un local que da a la calle por el costado: es la puerta que se ve dibujada
    /// en la fachada. No es otra puerta del local; usa la principal y solo cambia por donde se sale.
    /// </summary>
    public class ShopDoorFrente : MonoBehaviour
    {
        public ShopDoorTrigger principal;
        [Tooltip("Desde el edificio hasta el lugar donde queda el jugador al salir.")]
        public Vector3 returnOffset;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (principal == null || collision == null || !collision.CompareTag("Player")) return;
            Vector3 origen = transform.parent != null ? transform.parent.position : transform.position;
            principal.EnterFromFront(origen + returnOffset);
        }
    }
}
