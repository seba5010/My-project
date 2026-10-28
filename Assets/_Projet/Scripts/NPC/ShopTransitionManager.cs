using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Gestor centralizado de transiciones entre el exterior de la villa (02_Restaurant)
    /// y el interior temático de cada tienda comercial (04_ShopInterior).
    /// </summary>
    public static class ShopTransitionManager
    {
        public static string CurrentShopID = "shop_elena";
        public static string CurrentShopName = "Puesto Agrícola de Elena";
        public static string CurrentNPCID = "npc_elena";
        public static Vector3 ReturnPosition = new Vector3(-6f, 14.5f, 0f);
        public static bool HasReturnPosition = false;

        public static void EnterShop(string shopId, string shopName, string npcId, Vector3 exteriorPlayerPos)
        {
            CurrentShopID = shopId;
            CurrentShopName = string.IsNullOrEmpty(shopName) ? "Tienda Comercial" : shopName;
            CurrentNPCID = string.IsNullOrEmpty(npcId) ? "npc_elena" : npcId;
            ReturnPosition = exteriorPlayerPos;
            HasReturnPosition = true;

            Debug.Log($"[ShopTransitionManager] Entrando a '{CurrentShopName}' ({CurrentShopID}) atendido por {CurrentNPCID}. Retorno en {ReturnPosition}");
            SceneManager.LoadScene("04_ShopInterior");
        }

        public static void ExitShop()
        {
            Debug.Log($"[ShopTransitionManager] Saliendo de la tienda. Regresando a 02_Restaurant en {ReturnPosition}...");
            SceneManager.LoadScene("02_Restaurant");
        }
    }
}
