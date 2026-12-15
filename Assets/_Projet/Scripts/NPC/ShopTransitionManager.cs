using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Gestor centralizado de transiciones entre el exterior de la villa (02_Restaurant)
    /// y el interior temático de cada tienda comercial (04_ShopInterior).
    /// Persiste la posición de retorno en PlayerPrefs para sobrevivir a Domain Reloads.
    /// </summary>
    public static class ShopTransitionManager
    {
        private const string PrefHasReturn = "VDC_ShopHasReturn";
        private const string PrefReturnX = "VDC_ShopReturnX";
        private const string PrefReturnY = "VDC_ShopReturnY";
        private const string PrefReturnZ = "VDC_ShopReturnZ";
        private const string PrefShopID = "VDC_ShopCurrentID";
        private const string PrefShopName = "VDC_ShopCurrentName";
        private const string PrefNpcID = "VDC_ShopCurrentNPCID";

        private static string _currentShopID = "shop_elena";
        private static string _currentShopName = "Verdulería de Elena";
        private static string _currentNPCID = "npc_elena";
        private static Vector3 _returnPosition = new Vector3(0f, 19f, 0f);
        private static bool _hasReturnPosition = false;

        public static string CurrentShopID
        {
            get
            {
                if (!string.IsNullOrEmpty(_currentShopID)) return _currentShopID;
                return PlayerPrefs.GetString(PrefShopID, "shop_elena");
            }
            set
            {
                _currentShopID = value;
                PlayerPrefs.SetString(PrefShopID, value ?? "");
            }
        }

        public static string CurrentShopName
        {
            get
            {
                if (!string.IsNullOrEmpty(_currentShopName)) return _currentShopName;
                return PlayerPrefs.GetString(PrefShopName, "Tienda Comercial");
            }
            set
            {
                _currentShopName = value;
                PlayerPrefs.SetString(PrefShopName, value ?? "");
            }
        }

        public static string CurrentNPCID
        {
            get
            {
                if (!string.IsNullOrEmpty(_currentNPCID)) return _currentNPCID;
                return PlayerPrefs.GetString(PrefNpcID, "npc_elena");
            }
            set
            {
                _currentNPCID = value;
                PlayerPrefs.SetString(PrefNpcID, value ?? "");
            }
        }

        public static Vector3 ReturnPosition
        {
            get
            {
                if (_hasReturnPosition) return _returnPosition;
                if (PlayerPrefs.GetInt(PrefHasReturn, 0) == 1)
                {
                    return new Vector3(
                        PlayerPrefs.GetFloat(PrefReturnX, 0f),
                        PlayerPrefs.GetFloat(PrefReturnY, 19f),
                        PlayerPrefs.GetFloat(PrefReturnZ, 0f)
                    );
                }
                return _returnPosition;
            }
            set
            {
                _returnPosition = value;
                _hasReturnPosition = true;
                PlayerPrefs.SetFloat(PrefReturnX, value.x);
                PlayerPrefs.SetFloat(PrefReturnY, value.y);
                PlayerPrefs.SetFloat(PrefReturnZ, value.z);
                PlayerPrefs.SetInt(PrefHasReturn, 1);
                PlayerPrefs.Save();
            }
        }

        public static bool HasReturnPosition
        {
            get => _hasReturnPosition || (PlayerPrefs.GetInt(PrefHasReturn, 0) == 1);
            set
            {
                _hasReturnPosition = value;
                if (!value)
                {
                    PlayerPrefs.DeleteKey(PrefHasReturn);
                    PlayerPrefs.DeleteKey(PrefReturnX);
                    PlayerPrefs.DeleteKey(PrefReturnY);
                    PlayerPrefs.DeleteKey(PrefReturnZ);
                    PlayerPrefs.Save();
                }
            }
        }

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
