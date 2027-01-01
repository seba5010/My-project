using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Gestor centralizado de transiciones entre:
    /// - Interior del restaurante (02_Restaurant)
    /// - Ciudad de Vicuña (05_Vicuna)
    /// - Interior temático de cada tienda comercial (04_ShopInterior)
    /// Persiste posiciones de retorno en PlayerPrefs (Domain Reload safe) y sincroniza
    /// escena actual / posición exterior en SaveData de forma null-safe (R1 / R37).
    /// </summary>
    public static class ShopTransitionManager
    {
        public const string RestaurantSceneName = "02_Restaurant";
        public const string CitySceneName = "05_Vicuna";
        public const string ShopInteriorSceneName = "04_ShopInterior";

        /// <summary>
        /// Escena única que debe cargarse para entrar a la ciudad: Ciudad_Base si está
        /// disponible en Build Settings; si no, la escena monolítica 05_Vicuna.
        /// </summary>
        public static string EscenaCiudadParaCargar() =>
            SceneAvailability.CanLoad(VillaDelChef.URBAN.CiudadSecciones.EscenaBase)
                ? VillaDelChef.URBAN.CiudadSecciones.EscenaBase
                : CitySceneName;

        /// <summary>Punto de aparición interior frente a Entrance_DoubleDoors al volver al restaurante.</summary>
        public static readonly Vector3 DefaultRestaurantInteriorSpawn = new Vector3(0f, 3.0f, 0f);

        /// <summary>Punto de aparición exterior frente a RestaurantDoor en 05_Vicuna (fuera del trigger).</summary>
        public static readonly Vector3 DefaultCityRestaurantSpawn = new Vector3(56f, -13.4f, 0f);

        private const string PrefHasReturn = "VDC_ShopHasReturn";
        private const string PrefReturnX = "VDC_ShopReturnX";
        private const string PrefReturnY = "VDC_ShopReturnY";
        private const string PrefReturnZ = "VDC_ShopReturnZ";
        private const string PrefReturnScene = "VDC_ShopReturnScene";
        private const string PrefShopID = "VDC_ShopCurrentID";
        private const string PrefShopName = "VDC_ShopCurrentName";
        private const string PrefNpcID = "VDC_ShopCurrentNPCID";
        private const string PrefHasCityPos = "VDC_CityHasPos";
        private const string PrefCityPosX = "VDC_CityPosX";
        private const string PrefCityPosY = "VDC_CityPosY";
        private const string PrefCityPosZ = "VDC_CityPosZ";

        private static string _currentShopID = "shop_elena";
        private static string _currentShopName = "Verdulería de Elena";
        private static string _currentNPCID = "npc_elena";
        // Tras reiniciar, leer la escena guardada junto a las coordenadas de PlayerPrefs.
        private static string _returnSceneName;
        private static Vector3 _returnPosition = new Vector3(0f, 19f, 0f);
        private static bool _hasReturnPosition = false;
        private static Vector3 _lastCityPosition = DefaultCityRestaurantSpawn;
        private static bool _hasCityPosition = false;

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

        public static string ReturnSceneName
        {
            get
            {
                if (!string.IsNullOrEmpty(_returnSceneName)) return _returnSceneName;
                string stored = PlayerPrefs.GetString(PrefReturnScene, CitySceneName);
                return string.IsNullOrEmpty(stored) ? CitySceneName : stored;
            }
            set
            {
                _returnSceneName = string.IsNullOrEmpty(value) ? CitySceneName : value;
                PlayerPrefs.SetString(PrefReturnScene, _returnSceneName);
                PlayerPrefs.Save();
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
        internal static bool PendingInteriorEntry { get; set; }

        static ShopTransitionManager()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            IsTransitioning = false;
            if (!scene.IsValid()) return;

            if (string.Equals(scene.name, RestaurantSceneName, StringComparison.OrdinalIgnoreCase) ||
                VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(scene.name))
            {
                ShopInteriorController.RestoreSuspendedCanvases();
                SyncCurrentSceneToSave(scene.name);
            }
        }

        /// <summary>
        /// Guarda la escena actual en SaveData de forma null-safe (solo escenas jugables principales).
        /// </summary>
        public static void SyncCurrentSceneToSave(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            string escenaNormalizada;
            if (string.Equals(sceneName, RestaurantSceneName, StringComparison.OrdinalIgnoreCase))
            {
                escenaNormalizada = RestaurantSceneName;
            }
            else if (VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(sceneName))
            {
                // Cualquier escena de la ciudad (Ciudad_Base, secciones o 05_Vicuna)
                // se persiste siempre con el nombre canónico del guardado.
                escenaNormalizada = CitySceneName;
            }
            else
            {
                return;
            }

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) return;

            if (!string.Equals(save.currentSceneName, escenaNormalizada, StringComparison.Ordinal))
            {
                save.currentSceneName = escenaNormalizada;
                SaveManager.Instance.MarkDirty();
            }
        }

        /// <summary>
        /// Registra la última posición exterior en 05_Vicuna en memoria, PlayerPrefs y SaveData.
        /// </summary>
        public static void RecordExteriorPosition(Vector3 exteriorPos)
        {
            _lastCityPosition = exteriorPos;
            _hasCityPosition = true;

            PlayerPrefs.SetFloat(PrefCityPosX, exteriorPos.x);
            PlayerPrefs.SetFloat(PrefCityPosY, exteriorPos.y);
            PlayerPrefs.SetFloat(PrefCityPosZ, exteriorPos.z);
            PlayerPrefs.SetInt(PrefHasCityPos, 1);
            PlayerPrefs.Save();

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                save.hasExteriorPosition = true;
                save.exteriorPosX = exteriorPos.x;
                save.exteriorPosY = exteriorPos.y;
                save.exteriorPosZ = exteriorPos.z;
                SaveManager.Instance.MarkDirty();
            }
        }

        /// <summary>
        /// Intenta recuperar la última posición exterior guardada (prioridad: memoria/PlayerPrefs, luego SaveData).
        /// </summary>
        public static bool TryGetSavedExteriorPosition(out Vector3 exteriorPos)
        {
            if (_hasCityPosition)
            {
                exteriorPos = _lastCityPosition;
                return true;
            }

            if (PlayerPrefs.GetInt(PrefHasCityPos, 0) == 1)
            {
                exteriorPos = new Vector3(
                    PlayerPrefs.GetFloat(PrefCityPosX, DefaultCityRestaurantSpawn.x),
                    PlayerPrefs.GetFloat(PrefCityPosY, DefaultCityRestaurantSpawn.y),
                    PlayerPrefs.GetFloat(PrefCityPosZ, DefaultCityRestaurantSpawn.z)
                );
                return true;
            }

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.hasExteriorPosition)
            {
                exteriorPos = new Vector3(save.exteriorPosX, save.exteriorPosY, save.exteriorPosZ);
                return true;
            }

            exteriorPos = DefaultCityRestaurantSpawn;
            return false;
        }

        /// <summary>
        /// Prepara el estado de transición hacia 05_Vicuna sin cargar la escena (útil para tests EditMode).
        /// </summary>
        public static void PrepareTransitionToCity(Vector3? citySpawnOverride = null)
        {
            Vector3 targetPos = citySpawnOverride ?? DefaultCityRestaurantSpawn;
            ReturnSceneName = EscenaCiudadParaCargar();
            ReturnPosition = targetPos;
            HasReturnPosition = true;
            RecordExteriorPosition(targetPos);
            SyncCurrentSceneToSave(CitySceneName);
        }

        /// <summary>
        /// Prepara el estado de transición hacia 02_Restaurant sin cargar la escena (útil para tests EditMode).
        /// </summary>
        public static void PrepareTransitionToRestaurant(Vector3 exteriorPos, Vector3? interiorSpawnOverride = null)
        {
            RecordExteriorPosition(exteriorPos);
            ReturnSceneName = RestaurantSceneName;
            ReturnPosition = interiorSpawnOverride ?? DefaultRestaurantInteriorSpawn;
            HasReturnPosition = true;
            SyncCurrentSceneToSave(RestaurantSceneName);
        }

        public static Vector3 ResolverSpawnCiudadSeguro(Vector3 posicion)
        {
            Vector2 p = new Vector2(posicion.x, posicion.y);
            bool invalida = float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y);
            if (invalida) return DefaultCityRestaurantSpawn;
            if (VillaDelChef.URBAN.RedVialCiudad.EstaEnCalzada(p))
                return DefaultCityRestaurantSpawn;
            return posicion;
        }

        /// <summary>
        /// Consume la posición de spawn pendiente para la escena recién cargada.
        /// Si no hay retorno explícito en 05_Vicuna, usa la posición exterior guardada en SaveData si existe.
        /// </summary>
        public static bool ConsumePendingSpawnPosition(string activeSceneName, out Vector3 spawnPos)
        {
            // Continuar con la ciudad cerrada prevalece sobre un retorno urbano de otra sesión.
            if (PendingInteriorEntry && string.Equals(activeSceneName, RestaurantSceneName, StringComparison.OrdinalIgnoreCase))
            {
                PendingInteriorEntry = false;
                if (HasReturnPosition) HasReturnPosition = false;
                spawnPos = DefaultRestaurantInteriorSpawn;
                return true;
            }

            if (HasReturnPosition)
            {
                string destination = ReturnSceneName;
                bool destinoEsCiudad = VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(destination);
                bool activaEsCiudad = VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(activeSceneName);
                if (destinoEsCiudad) destination = EscenaCiudadParaCargar();

                if (string.Equals(destination, activeSceneName, StringComparison.OrdinalIgnoreCase) ||
                    (destinoEsCiudad && activaEsCiudad))
                {
                    spawnPos = activaEsCiudad ? ResolverSpawnCiudadSeguro(ReturnPosition) : ReturnPosition;
                    HasReturnPosition = false;
                    return true;
                }

                // Retorno heredado de una build con escenas que ya no están disponibles.
                HasReturnPosition = false;
            }

            if (VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(activeSceneName) &&
                TryGetSavedExteriorPosition(out Vector3 savedCityPos))
            {
                spawnPos = ResolverSpawnCiudadSeguro(savedCityPos);
                return true;
            }

            spawnPos = Vector3.zero;
            return false;
        }

        private static bool CanEnterUrbanScene(string sceneName, Vector3? warningPosition = null)
        {
            bool available = SceneAvailability.CanLoad(sceneName);
            if (CityAccessConfig.IsCityAccessAllowed(out string reason))
            {
                if (available) return true;
                reason = "Próximamente";
            }

            ShowAccessWarning(reason, warningPosition);
            return false;
        }

        private static GameObject accessWarning;

        internal static void ShowAccessWarning(string message, Vector3? position = null)
        {
            if (!Application.isPlaying) return;
            // ShopInteriorController suspende los demás canvas, incluido el de textos flotantes.
            if (position.HasValue && FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.ShowWarning(message, position.Value);
                return;
            }

            if (accessWarning != null) return;
            accessWarning = new GameObject("CityAccessWarning", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            var canvas = accessWarning.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = accessWarning.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var label = new GameObject("Message", typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
            label.transform.SetParent(accessWarning.transform, false);
            label.rectTransform.anchorMin = new Vector2(0.05f, 0.60f);
            label.rectTransform.anchorMax = new Vector2(0.95f, 0.85f);
            label.rectTransform.sizeDelta = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = message;
            UIFontHelper.ApplyCozyStyle(label, 20, Color.white, true);
            UnityEngine.Object.Destroy(accessWarning, 2f);
        }

        /// <summary>
        /// Determina la escena a la que debe regresar el jugador al salir de un local interior.
        /// </summary>
        public static string ResolverEscenaRetorno(string activeSceneName)
        {
            if (string.Equals(activeSceneName, RestaurantSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return RestaurantSceneName;
            }
            if (VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(activeSceneName))
            {
                return activeSceneName;
            }
            return CitySceneName;
        }

        public static bool EnterShop(string shopId, string shopName, string npcId, Vector3 exteriorPlayerPos)
        {
            if (IsTransitioning) return false;

            bool esTiendaClasica = !string.IsNullOrWhiteSpace(shopId) &&
                                   shopId.Trim().StartsWith("shop_", StringComparison.OrdinalIgnoreCase);
            if (!esTiendaClasica && !VillaDelChef.URBAN.Interiores.InteriorLocalCatalogo.TieneDatosYFondo(shopId))
            {
                ShowAccessWarning("Todavía está cerrado, vuelve pronto", exteriorPlayerPos + Vector3.up);
                return false;
            }

            if (!CanEnterUrbanScene(ShopInteriorSceneName, exteriorPlayerPos + Vector3.up)) return false;
            string activeName = SceneManager.GetActiveScene().name;
            if (string.Equals(activeName, ShopInteriorSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            CurrentShopID = shopId;
            CurrentShopName = string.IsNullOrEmpty(shopName) ? "Tienda Comercial" : shopName;
            bool usaInteriorConDatos = VillaDelChef.URBAN.Interiores.InteriorLocalCatalogo.Existe(shopId);
            CurrentNPCID = string.IsNullOrEmpty(npcId) ? (usaInteriorConDatos ? "" : "npc_elena") : npcId;
            ReturnSceneName = ResolverEscenaRetorno(activeName);
            ReturnPosition = exteriorPlayerPos;
            HasReturnPosition = true;
            RecordExteriorPosition(exteriorPlayerPos);
            VillaDelChef.URBAN.Interiores.RecorridoInterior.Actual.Limpiar();
            IsTransitioning = true;

            Debug.Log($"[ShopTransitionManager] Entrando a '{CurrentShopName}' ({CurrentShopID}) atendido por {CurrentNPCID}. Retorno a {ReturnSceneName} en {ReturnPosition}");
            try
            {
                SceneManager.LoadScene(ShopInteriorSceneName);
                return true;
            }
            catch (Exception exception)
            {
                IsTransitioning = false;
                Debug.LogError($"[ShopTransitionManager] No se pudo cargar {ShopInteriorSceneName}: {exception.Message}");
                return false;
            }
        }

        public static bool ExitShop()
        {
            if (IsTransitioning) return false;
            string targetScene = ReturnSceneName;
            if (string.IsNullOrEmpty(targetScene) ||
                string.Equals(targetScene, ShopInteriorSceneName, StringComparison.OrdinalIgnoreCase) ||
                VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(targetScene))
            {
                targetScene = EscenaCiudadParaCargar();
            }

            if (!string.Equals(targetScene, RestaurantSceneName, StringComparison.OrdinalIgnoreCase) &&
                !CanEnterUrbanScene(targetScene)) return false;

            if (string.Equals(SceneManager.GetActiveScene().name, targetScene, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            VillaDelChef.URBAN.Interiores.RecorridoInterior.Actual.Limpiar();
            IsTransitioning = true;
            Debug.Log($"[ShopTransitionManager] Saliendo de la tienda. Regresando a {targetScene} en {ReturnPosition}...");
            try
            {
                SceneManager.LoadScene(targetScene);
                return true;
            }
            catch (Exception exception)
            {
                IsTransitioning = false;
                Debug.LogError($"[ShopTransitionManager] No se pudo cargar {targetScene}: {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Sale desde 02_Restaurant por Entrance_DoubleDoors hacia 05_Vicuna frente a RestaurantDoor.
        /// </summary>
        public static bool ExitRestaurantToVicuna(Vector3? citySpawnOverride = null)
        {
            if (IsTransitioning) return false;
            string escenaCiudad = EscenaCiudadParaCargar();
            if (!CanEnterUrbanScene(escenaCiudad)) return false;
            if (VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(SceneManager.GetActiveScene().name))
            {
                return false;
            }

            PrepareTransitionToCity(citySpawnOverride);
            IsTransitioning = true;
            Debug.Log($"[ShopTransitionManager] Saliendo del restaurante hacia {escenaCiudad} en {ReturnPosition}.");
            try
            {
                SceneManager.LoadScene(escenaCiudad);
                return true;
            }
            catch (Exception exception)
            {
                IsTransitioning = false;
                Debug.LogError($"[ShopTransitionManager] No se pudo cargar {escenaCiudad}: {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Entra desde 05_Vicuna por RestaurantDoor hacia 02_Restaurant en la entrada interior.
        /// </summary>
        public static bool EnterRestaurantFromVicuna(Vector3 exteriorReturnPos, Vector3? restaurantSpawnOverride = null)
        {
            if (IsTransitioning) return false;
            if (string.Equals(SceneManager.GetActiveScene().name, RestaurantSceneName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            PrepareTransitionToRestaurant(exteriorReturnPos, restaurantSpawnOverride);
            IsTransitioning = true;
            Debug.Log($"[ShopTransitionManager] Entrando al restaurante {RestaurantSceneName} en {ReturnPosition} (exterior guardado: {exteriorReturnPos}).");
            try
            {
                SceneManager.LoadScene(RestaurantSceneName);
                return true;
            }
            catch (Exception exception)
            {
                IsTransitioning = false;
                Debug.LogError($"[ShopTransitionManager] No se pudo cargar {RestaurantSceneName}: {exception.Message}");
                return false;
            }
        }

        /// <summary>
        /// Limpia el estado estático y de PlayerPrefs (exclusivo para suites de pruebas).
        /// </summary>
        public static void ResetTransitionStateForTests()
        {
            PendingInteriorEntry = false;
            IsTransitioning = false;
            VillaDelChef.URBAN.Interiores.RecorridoInterior.Actual.Limpiar();
            _hasReturnPosition = false;
            _hasCityPosition = false;
            _returnSceneName = null;
            _returnPosition = new Vector3(0f, 19f, 0f);
            _lastCityPosition = DefaultCityRestaurantSpawn;
            PlayerPrefs.DeleteKey(PrefHasReturn);
            PlayerPrefs.DeleteKey(PrefReturnX);
            PlayerPrefs.DeleteKey(PrefReturnY);
            PlayerPrefs.DeleteKey(PrefReturnZ);
            PlayerPrefs.DeleteKey(PrefReturnScene);
            PlayerPrefs.DeleteKey(PrefHasCityPos);
            PlayerPrefs.DeleteKey(PrefCityPosX);
            PlayerPrefs.DeleteKey(PrefCityPosY);
            PlayerPrefs.DeleteKey(PrefCityPosZ);
            PlayerPrefs.Save();
        }
    }
}
