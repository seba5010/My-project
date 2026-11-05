using System;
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
        public static string CurrentShopName = "Verdulería de Elena";
        public static string CurrentNPCID = "npc_elena";
        public static Vector3 ReturnPosition = new Vector3(0f, 19f, 0f);
        public static bool HasReturnPosition = false;
        public static bool IsTransitioning { get; private set; }

        static ShopTransitionManager()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // El cargue ya terminó; se permite volver a entrar o salir.
            IsTransitioning = false;
            if (string.Equals(scene.name, "02_Restaurant", StringComparison.OrdinalIgnoreCase))
            {
                ShopInteriorController.RestoreSuspendedCanvases();
            }
        }

        public static bool EnterShop(string shopId, string shopName, string npcId, Vector3 exteriorPlayerPos)
        {
            if (IsTransitioning) return false;
            if (string.Equals(SceneManager.GetActiveScene().name, "04_ShopInterior", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            CurrentShopID = shopId;
            CurrentShopName = string.IsNullOrEmpty(shopName) ? "Tienda Comercial" : shopName;
            CurrentNPCID = string.IsNullOrEmpty(npcId) ? "npc_elena" : npcId;
            ReturnPosition = exteriorPlayerPos;
            HasReturnPosition = true;
            IsTransitioning = true;

            Debug.Log($"[ShopTransitionManager] Entrando a '{CurrentShopName}' ({CurrentShopID}) atendido por {CurrentNPCID}. Retorno en {ReturnPosition}");
            try
            {
                SceneManager.LoadScene("04_ShopInterior");
                return true;
            }
            catch (Exception exception)
            {
                IsTransitioning = false;
                Debug.LogError($"[ShopTransitionManager] No se pudo cargar 04_ShopInterior: {exception.Message}");
                return false;
            }
        }

        public static bool ExitShop()
        {
            if (IsTransitioning) return false;
            if (string.Equals(SceneManager.GetActiveScene().name, "02_Restaurant", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            IsTransitioning = true;
            Debug.Log($"[ShopTransitionManager] Saliendo de la tienda. Regresando a 02_Restaurant en {ReturnPosition}...");
            try
            {
                SceneManager.LoadScene("02_Restaurant");
                return true;
            }
            catch (Exception exception)
            {
                IsTransitioning = false;
                Debug.LogError($"[ShopTransitionManager] No se pudo cargar 02_Restaurant: {exception.Message}");
                return false;
            }
        }
    }
}
