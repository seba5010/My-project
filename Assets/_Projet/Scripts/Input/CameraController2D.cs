using UnityEngine;
using UnityEngine.EventSystems;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;

namespace VillaDelChef.PlayerInput
{
    public class CameraController2D : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool warnedLegacyScroll;
#endif

        public static CameraController2D Instance { get; private set; }

        [Header("Target Camera")]
        public Camera targetCamera;

        [Header("Target Tracking")]
        public Transform targetToFollow;
        public bool isFollowing = true;
        public Vector2 followOffset = Vector2.zero;
        private float _nextPlayerSearchTime;
        private const float PlayerSearchRetryInterval = 1f;

        [Header("Zoom Bounds")]
        public float minZoom = 3.5f;
        public float maxZoom = 12f;
        public float defaultZoom = 7.5f;
        [SerializeField, Min(0.1f)] private float zoomExterior = 9f;
        public float ZoomExterior => Mathf.Clamp(zoomExterior, minZoom, maxZoom);
        private bool enVicuna;
        private bool IsCameraInputBlocked => UIInputFocusGuard.BlocksWorldMovementAndCamera;
        // Guard unificado (R36): bloquea cámara si teléfono, cocina o texto están activos (modo construcción permite pan/zoom libre fuera de UI/mueble).
        // Fin guard unificado R36.

        internal static bool TryGetCityBounds(out Rect zona)
        {
            zona = default;
            var raiz = GameObject.Find("WorldBounds_Vicuna2026");
            if (raiz == null) return false;
            BoxCollider2D Borde(string lado) =>
                (raiz.transform.Find("WorldBounds_" + lado) is var transformRef && transformRef != null ? transformRef.GetComponent<BoxCollider2D>() : null);
            var oeste = Borde("West");
            var este = Borde("East");
            var sur = Borde("South");
            var norte = Borde("North");
            if (!oeste || !este || !sur || !norte) return false;
            zona = Rect.MinMaxRect(oeste.bounds.max.x, sur.bounds.max.y, este.bounds.min.x, norte.bounds.min.y);
            return zona.width > 1f && zona.height > 1f;
        }
        public float zoomSpeed = 0.08f;

        [Header("Pan Settings")]
        public float panSpeed = 1f;
        public float panDamping = 8f;

        [Header("World Limits")]
        public Vector2 minBounds = new Vector2(-28.0f, -23.0f);
        public Vector2 maxBounds = new Vector2(91.0f, 61.0f);
        [Tooltip("Mantiene estos límites para escenas con encuadre propio, como el interior de las tiendas o el restaurante.")]
        public bool useCustomBounds;
        [Tooltip("R1C / R37: Expande dinámicamente los límites desde baseMinBounds/baseMaxBounds sumando habitaciones RestaurantExpansionRoom desbloqueadas.")]
        public bool dynamicRoomBounds;
        public Vector2 baseMinBounds = new Vector2(-9.0f, -12.0f);
        public Vector2 baseMaxBounds = new Vector2(9.0f, 6.0f);

        private Vector3 targetPosition;
        private float targetZoom;

        public Vector3 TargetPosition => targetPosition;
        public float TargetZoom => targetZoom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance == null || Instance.gameObject == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
                if (targetCamera == null) targetCamera = VillaDelChef.Core.MainCameraCache.Get();
            }

            targetPosition = transform.position;
            targetZoom = targetCamera != null ? targetCamera.orthographicSize : defaultZoom;
        }

        private void OnEnable()
        {
            GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
        }

        private void OnDestroy()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleExpansionUnlocked(ExpansionSO _)
        {
            if (dynamicRoomBounds)
            {
                RefreshInteriorRoomBounds();
            }
        }

        private void Start()
        {
            enVicuna = VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(gameObject.scene.name);
            if (enVicuna)
            {
                isFollowing = true;
                followOffset = Vector2.zero;
                defaultZoom = targetZoom = ZoomExterior;
                if (targetCamera != null) targetCamera.orthographicSize = targetZoom;
                if (TryGetCityBounds(out Rect zona))
                {
                    useCustomBounds = true;
                    minBounds = zona.min;
                    maxBounds = zona.max;
                }
                else
                {
                    // Si los bordes serializados aún no están listos, usar el rectángulo
                    // canónico de Vicuña Centro para no caer en los límites del restaurante.
                    RectInt limite = VillaDelChef.URBAN.CiudadSecciones.LimitesCentro;
                    useCustomBounds = true;
                    minBounds = new Vector2(limite.xMin, limite.yMin);
                    maxBounds = new Vector2(limite.xMax, limite.yMax);
                }
            }
            if (dynamicRoomBounds)
            {
                useCustomBounds = true;
                isFollowing = true;
                followOffset = Vector2.zero;
                RefreshInteriorRoomBounds();
            }

            // Si no se asignó manualmente un target, buscar al protagonista
            if (targetToFollow == null)
            {
                FindAndFollowPlayer(snapImmediately: true);
            }
            else
            {
                // Centrar inmediatamente la cámara sobre el protagonista en el primer frame
                SnapToTarget();
            }

            // Asegurar que la cámara cubra toda la Plaza Gabriela Mistral y el este de Vicuña
            if (!useCustomBounds && (maxBounds.x < 90f || maxBounds.y < 60f))
            {
                minBounds = new Vector2(-28.0f, -23.0f);
                maxBounds = new Vector2(75.0f, 43.0f);
            }
        }

        private void Update()
        {
            // Si el target se perdió o aún no se encontraba, intentar enlazarlo
            if (targetToFollow == null)
            {
                if (Time.unscaledTime >= _nextPlayerSearchTime)
                {
                    _nextPlayerSearchTime = Time.unscaledTime + PlayerSearchRetryInterval;
                    FindAndFollowPlayer(snapImmediately: true);
                }
            }

            // Zoom directo con la rueda del ratón en PC
            if (IsCameraInputBlocked) return;
            HandleMouseWheelZoom();

            // Tecla de acceso rápido para re-centrar la cámara en el personaje (Espacio o C)
            if (!VillaDelChef.UI.UIInputFocusGuard.IsTextInputFocused &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.C)))
            {
                ResumeFollowing();
                if (targetToFollow != null)
                {
                    SnapToTarget();
                }
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;

            // Interpolación de zoom (zoom suave)
            targetCamera.orthographicSize = Mathf.Lerp(targetCamera.orthographicSize, targetZoom, Time.deltaTime * panDamping);

            // Seguimiento suave del personaje objetivo cuando el modo follow está activo
            if (isFollowing && targetToFollow != null)
            {
                targetPosition = new Vector3(
                    targetToFollow.position.x + followOffset.x,
                    targetToFollow.position.y + followOffset.y,
                    transform.position.z
                );
                ClampPosition();
            }

            // Interpolación de posición (pan suave)
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * panDamping);
            if (enVicuna || useCustomBounds) transform.position = PosicionAcotada(transform.position);
        }

        private void HandleMouseWheelZoom()
        {
            if (IsCameraInputBlocked)
            {
                return;
            }
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
            {
                return;
            }

            float scroll = 0f;

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null)
            {
                scroll = UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            }
#endif
            try
            {
                if (Mathf.Abs(scroll) < 0.001f)
                {
                    scroll = Input.GetAxis("Mouse ScrollWheel");
                }
            }
            catch (System.Exception)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (!warnedLegacyScroll)
                {
                    warnedLegacyScroll = true;
                    Debug.LogWarning("[CameraController2D] No se pudo leer Mouse ScrollWheel con la entrada legacy.");
                }
#endif
            }

            if (Mathf.Abs(scroll) > 0.01f)
            {
                // Normalizar delta según provenga de GetAxis (~0.1 por notch) o InputSystem (~120 por notch)
                float delta = Mathf.Abs(scroll) > 5f ? Mathf.Sign(scroll) * 1.2f : scroll * 12f;
                Zoom(delta);
            }
        }

        public void FindAndFollowPlayer(bool snapImmediately = false)
        {
            Transform playerTransform = null;
            if (PlayerController.Instance != null)
            {
                playerTransform = PlayerController.Instance.transform;
            }
            else
            {
                GameObject player = (GameObject.FindWithTag("Player") is var gameObjectRef && gameObjectRef != null ? gameObjectRef
                                 : (GameObject.Find("PlayerAvatar_Chef") is var gameObjectRef2 && gameObjectRef2 != null ? gameObjectRef2
                                 : GameObject.Find("PlayerAvatar")));
                if (player != null) playerTransform = player.transform;
            }

            if (playerTransform != null)
            {
                SetTarget(playerTransform, snapImmediately);
            }
        }

        public void SetTarget(Transform newTarget, bool snapImmediately = false)
        {
            targetToFollow = newTarget;
            isFollowing = true;
            if (newTarget != null)
            {
                targetPosition = new Vector3(
                    newTarget.position.x + followOffset.x,
                    newTarget.position.y + followOffset.y,
                    transform.position.z
                );
                ClampPosition();
                if (snapImmediately)
                {
                    transform.position = targetPosition;
                }
            }
        }

        public void SnapToTarget()
        {
            if (targetToFollow != null)
            {
                targetPosition = new Vector3(
                    targetToFollow.position.x + followOffset.x,
                    targetToFollow.position.y + followOffset.y,
                    transform.position.z
                );
                ClampPosition();
                transform.position = targetPosition;
            }
        }

        public void ResumeFollowing()
        {
            isFollowing = true;
        }

        public void Pan(Vector2 deltaWorld)
        {
            if (IsCameraInputBlocked) return;
            // Al arrastrar manualmente la cámara para explorar el mapa, pausamos el seguimiento automático
            isFollowing = false;
            targetPosition -= new Vector3(deltaWorld.x * panSpeed, deltaWorld.y * panSpeed, 0f);
            ClampPosition();
        }

        public void Zoom(float deltaZoom)
        {
            if (IsCameraInputBlocked) return;
            targetZoom = Mathf.Clamp(targetZoom - deltaZoom * zoomSpeed, minZoom, maxZoom);
            ClampPosition();
        }

        public void SetZoom(float zoom)
        {
            targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            ClampPosition();
        }

        public void FocusOn(Vector3 worldPos)
        {
            isFollowing = false;
            targetPosition = new Vector3(worldPos.x + followOffset.x, worldPos.y + followOffset.y, transform.position.z);
            ClampPosition();
        }

        public void PanToPosition(Vector3 worldPos, float zoom = -1f)
        {
            isFollowing = false;
            targetPosition = new Vector3(worldPos.x + followOffset.x, worldPos.y + followOffset.y, transform.position.z);
            if (zoom > 0f) targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            ClampPosition();
        }

        /// <summary>
        /// Configura y bloquea la cámara para escenas interiores (ej. tiendas),
        /// impidiendo que los límites exteriores de la villa descalibren el encuadre.
        /// </summary>
        public void SetupInteriorCamera(Vector2 min, Vector2 max, float zoom = 7.2f)
        {
            useCustomBounds = true;
            minBounds = min;
            maxBounds = max;
            minZoom = zoom;
            maxZoom = zoom;
            defaultZoom = zoom;
            targetZoom = zoom;
            if (targetCamera != null)
            {
                targetCamera.orthographic = true;
                targetCamera.orthographicSize = zoom;
            }
            ClampPosition();
        }

        /// <summary>
        /// R1C / R37: Configura seguimiento centrado en el jugador para el interior del restaurante,
        /// acotado a los muros del edificio base + habitaciones desbloqueadas y con zoom cercano móvil.
        /// </summary>
        public void SetupInteriorFollowCamera(Vector2 buildingMin, Vector2 buildingMax, float zoom = 5.0f, float minZ = 3.5f, float maxZ = 7.5f)
        {
            useCustomBounds = true;
            dynamicRoomBounds = true;
            isFollowing = true;
            followOffset = Vector2.zero;
            baseMinBounds = buildingMin;
            baseMaxBounds = buildingMax;
            minBounds = buildingMin;
            maxBounds = buildingMax;
            minZoom = minZ;
            maxZoom = maxZ;
            defaultZoom = zoom;
            targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            if (targetCamera != null)
            {
                targetCamera.orthographic = true;
                targetCamera.orthographicSize = targetZoom;
            }
            RefreshInteriorRoomBounds();
        }

        /// <summary>
        /// Recalcula minBounds y maxBounds combinando el edificio base con todas las habitaciones
        /// RestaurantExpansionRoom actualmente desbloqueadas.
        /// </summary>
        public void RefreshInteriorRoomBounds()
        {
            Vector2 computedMin = baseMinBounds;
            Vector2 computedMax = baseMaxBounds;

            RestaurantExpansionRoom[] rooms = Object.FindObjectsByType<RestaurantExpansionRoom>(FindObjectsInactive.Include);
            for (int i = 0; i < rooms.Length; i++)
            {
                RestaurantExpansionRoom room = rooms[i];
                if (room == null || !room.IsUnlocked) continue;
                Rect r = room.RoomBounds;
                if (r.width <= 0f || r.height <= 0f) continue;

                computedMin.x = Mathf.Min(computedMin.x, r.xMin);
                computedMin.y = Mathf.Min(computedMin.y, r.yMin);
                computedMax.x = Mathf.Max(computedMax.x, r.xMax);
                computedMax.y = Mathf.Max(computedMax.y, r.yMax);
            }

            minBounds = computedMin;
            maxBounds = computedMax;
            ClampPosition();
        }

        private void ClampPosition()
        {
            targetPosition = PosicionAcotada(targetPosition, targetZoom);
        }

        private Vector3 PosicionAcotada(Vector3 pos)
        {
            float vertExtent = (targetCamera != null && targetCamera.orthographic) ? targetCamera.orthographicSize : targetZoom;
            return PosicionAcotada(pos, vertExtent);
        }

        private Vector3 PosicionAcotada(Vector3 pos, float vertExtent)
        {
            float aspect = (targetCamera != null && targetCamera.aspect > 0.01f) ? targetCamera.aspect : (16f / 9f);
            float horzExtent = vertExtent * aspect;

            float minX = minBounds.x + horzExtent;
            float maxX = maxBounds.x - horzExtent;
            float minY = minBounds.y + vertExtent;
            float maxY = maxBounds.y - vertExtent;

            if (minX > maxX)
            {
                pos.x = (minBounds.x + maxBounds.x) * 0.5f;
            }
            else
            {
                pos.x = Mathf.Clamp(pos.x, minX, maxX);
            }

            if (minY > maxY)
            {
                pos.y = (minBounds.y + maxBounds.y) * 0.5f;
            }
            else
            {
                pos.y = Mathf.Clamp(pos.y, minY, maxY);
            }
            return pos;
        }
    }
}
