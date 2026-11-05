using UnityEngine;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Marca una habitación de tienda horneada en la escena para que
    /// <see cref="ShopInteriorController"/> pueda activar la tienda correcta
    /// sin reconstruirla en tiempo de ejecución.
    /// </summary>
    public class BakedShopRoom : MonoBehaviour
    {
        public string shopID;
    }
}
