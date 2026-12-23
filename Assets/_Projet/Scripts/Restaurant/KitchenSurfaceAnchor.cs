using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Ancla un prop decorativo de cocina sobre la cubierta superior de un mueble anfitrión
    /// (mesón, estación de cocina o gabinete), calculando su posición desde los bounds reales
    /// del SpriteRenderer del anfitrión y garantizando un sortingOrder estrictamente superior.
    /// </summary>
    [DisallowMultipleComponent]
    public class KitchenSurfaceAnchor : MonoBehaviour
    {
        [Tooltip("Transform del mueble anfitrión sobre cuya cubierta se apoya este prop.")]
        public Transform host;

        [Tooltip("Desplazamiento local (X, Y) sobre la cubierta calculada del anfitrión.")]
        public Vector2 localOffset = Vector2.zero;

        [Tooltip("Margen vertical restado a bounds.max.y del anfitrión para apoyar el prop sobre la cubierta (y no flotando sobre el borde superior).")]
        [Min(0f)]
        public float topMargin = 0.22f;

        [Tooltip("Incremento de sortingOrder sobre el anfitrión (siempre >= 1 para quedar delante).")]
        [Min(1)]
        public int sortingOrderOffset = 1;

        private void Awake()
        {
            // La escena original guarda estos tres props fuera del ?rbol de su estaci?n.
            if (KitchenFurniturePresentation.IsLegacyUtensil(name) && TryGetComponent<SpriteRenderer>(out var prop))
                prop.forceRenderingOff = true;
            if (IsManagedBySocketHost()) return;
            SnapToHost(allowPresentationRefresh: true);
        }

        private void Start()
        {
            if (IsManagedBySocketHost()) return;
            SnapToHost(allowPresentationRefresh: true);
        }

        private bool IsManagedBySocketHost()
        {
            return transform.parent != null &&
                   transform.parent.name.StartsWith(FurnitureSocketHost.SocketPrefix, System.StringComparison.Ordinal) &&
                   transform.parent.GetComponentInParent<FurnitureSocketHost>() != null;
        }

        private void OnValidate()
        {
            if (topMargin < 0f) topMargin = 0f;
            if (sortingOrderOffset < 1) sortingOrderOffset = 1;

            if (host != null && host != transform)
            {
                SnapToHost(allowPresentationRefresh: false);
            }
        }

        /// <summary>
        /// Calcula la posición objetivo (host.position + topOffset) y el sortingOrder objetivo
        /// a partir de los bounds del SpriteRenderer activo del anfitrión.
        /// </summary>
        public bool TryComputeAnchor(out Vector3 targetPosition, out Vector3 topOffset, out int targetSortingOrder, out int targetSortingLayerID, bool allowPresentationRefresh = false)
        {
            targetPosition = transform.position;
            topOffset = Vector3.zero;
            targetSortingOrder = 0;
            targetSortingLayerID = 0;

            if (host == null || host == transform)
                return false;

            if (!TryResolveHostVisual(host, allowPresentationRefresh, out Bounds hostBounds, out int hostSortingOrder, out int hostSortingLayerID))
                return false;

            float surfaceY = hostBounds.max.y - Mathf.Max(0f, topMargin);
            topOffset = new Vector3(
                (hostBounds.center.x - host.position.x) + localOffset.x,
                (surfaceY - host.position.y) + localOffset.y,
                0f);

            targetPosition = new Vector3(
                host.position.x + topOffset.x,
                host.position.y + topOffset.y,
                transform.position.z);

            targetSortingOrder = hostSortingOrder + Mathf.Max(1, sortingOrderOffset);
            targetSortingLayerID = hostSortingLayerID;
            return true;
        }

        /// <summary>
        /// Posiciona este prop sobre la cubierta de su anfitrión y ajusta su sortingOrder.
        /// </summary>
        public bool SnapToHost(bool allowPresentationRefresh = true)
        {
            if (!TryComputeAnchor(out Vector3 targetPos, out _, out int targetSortOrder, out int targetSortLayer, allowPresentationRefresh))
                return false;

            transform.position = targetPos;
            transform.localRotation = Quaternion.identity;

            SpriteRenderer propRenderer = GetComponent<SpriteRenderer>();
            if (propRenderer != null)
            {
                propRenderer.sortingLayerID = targetSortLayer;
                propRenderer.sortingOrder = targetSortOrder;
            }

            return true;
        }

        /// <summary>
        /// Configura el anfitrión y parámetros de cubierta y aplica el ajuste de inmediato.
        /// </summary>
        public bool ConfigureAndSnap(Transform targetHost, Vector2 offset, float margin = 0.22f, int orderOffset = 1)
        {
            host = targetHost;
            localOffset = offset;
            topMargin = Mathf.Max(0f, margin);
            sortingOrderOffset = Mathf.Max(1, orderOffset);
            return SnapToHost(allowPresentationRefresh: true);
        }

        /// <summary>
        /// Recorre todos los KitchenSurfaceAnchor presentes en las escenas cargadas y los ajusta a sus anfitriones.
        /// </summary>
        public static int SnapAllInScene()
        {
            KitchenSurfaceAnchor[] anchors = Object.FindObjectsByType<KitchenSurfaceAnchor>(FindObjectsInactive.Include);
            int snapped = 0;
            for (int i = 0; i < anchors.Length; i++)
            {
                KitchenSurfaceAnchor anchor = anchors[i];
                if (anchor != null && anchor.SnapToHost(allowPresentationRefresh: true))
                {
                    snapped++;
                }
            }
            return snapped;
        }

        /// <summary>
        /// Recorre todos los KitchenSurfaceAnchor dentro de una escena específica y los ajusta a sus anfitriones.
        /// </summary>
        public static int SnapAllInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return 0;

            int snapped = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                KitchenSurfaceAnchor[] anchors = roots[r].GetComponentsInChildren<KitchenSurfaceAnchor>(true);
                for (int i = 0; i < anchors.Length; i++)
                {
                    KitchenSurfaceAnchor anchor = anchors[i];
                    if (anchor != null && anchor.SnapToHost(allowPresentationRefresh: true))
                    {
                        snapped++;
                    }
                }
            }
            return snapped;
        }

        /// <summary>
        /// Resuelve los bounds efectivos y el sortingOrder del mueble anfitrión, contemplando tanto
        /// SpriteRenderers directos como módulos con KitchenFurniturePresentation (hijo KitchenVisual).
        /// </summary>
        public static bool TryResolveHostVisual(
            Transform hostTransform,
            bool allowPresentationRefresh,
            out Bounds bounds,
            out int sortingOrder,
            out int sortingLayerID)
        {
            bounds = new Bounds(hostTransform != null ? hostTransform.position : Vector3.zero, Vector3.one);
            sortingOrder = 0;
            sortingLayerID = 0;

            if (hostTransform == null)
                return false;

            SpriteRenderer rootRenderer = hostTransform.GetComponent<SpriteRenderer>();

            if (allowPresentationRefresh)
            {
                KitchenFurniturePresentation presentation = hostTransform.GetComponent<KitchenFurniturePresentation>();
                if (presentation != null && hostTransform.gameObject.activeInHierarchy)
                {
                    presentation.Refresh();
                }
            }

            // 1. Preferir hijo KitchenVisual si está activo (usado por KitchenFurniturePresentation cuando desactiva el SpriteRenderer raíz)
            SpriteRenderer activeVisual = FindKitchenVisualRenderer(hostTransform);
            if (activeVisual != null && activeVisual.enabled && activeVisual.sprite != null)
            {
                bounds = activeVisual.bounds;
                sortingOrder = rootRenderer != null
                    ? Mathf.Max(activeVisual.sortingOrder, rootRenderer.sortingOrder)
                    : activeVisual.sortingOrder;
                sortingLayerID = activeVisual.sortingLayerID;
                return true;
            }

            // 2. SpriteRenderer directo en el anfitrión
            if (rootRenderer != null && rootRenderer.sprite != null)
            {
                sortingOrder = rootRenderer.sortingOrder;
                sortingLayerID = rootRenderer.sortingLayerID;

                if (rootRenderer.enabled && rootRenderer.bounds.size.sqrMagnitude > 0.0001f)
                {
                    bounds = rootRenderer.bounds;
                    return true;
                }

                // Fallback si el renderer raíz está deshabilitado antes de inicializar KitchenVisual
                bounds = TransformSpriteBounds(hostTransform, rootRenderer.sprite.bounds);
                return true;
            }

            // 3. Cualquier SpriteRenderer hijo con sprite válido (excluyendo hijos colocados sobre sockets/vajilla/sombras)
            SpriteRenderer[] childRenderers = hostTransform.GetComponentsInChildren<SpriteRenderer>(false);
            for (int i = 0; i < childRenderers.Length; i++)
            {
                SpriteRenderer sr = childRenderers[i];
                if (sr == null || !sr.enabled || sr.sprite == null || sr.bounds.size.sqrMagnitude <= 0.0001f)
                    continue;
                if (IsExcludedOverlayChild(hostTransform, sr.transform))
                    continue;

                bounds = sr.bounds;
                sortingOrder = sr.sortingOrder;
                sortingLayerID = sr.sortingLayerID;
                return true;
            }

            // 4. Fallback geométrico mínimo si el anfitrión no tiene SpriteRenderer
            bounds = new Bounds(hostTransform.position, Vector3.one);
            sortingOrder = rootRenderer != null ? rootRenderer.sortingOrder : 2;
            sortingLayerID = rootRenderer != null ? rootRenderer.sortingLayerID : 0;
            return true;
        }

        private static bool IsExcludedOverlayChild(Transform hostTransform, Transform candidate)
        {
            if (candidate == null || candidate == hostTransform) return false;

            Transform current = candidate;
            while (current != null && current != hostTransform)
            {
                string n = current.name;
                if (n.StartsWith(FurnitureSocketHost.SocketPrefix, System.StringComparison.Ordinal) ||
                    n == "TableServingVisuals" ||
                    n == "ServingVisuals" ||
                    n == "ContactShadow" ||
                    n == "DirtyIndicator" ||
                    n == "DirtyDishesVisual" ||
                    n.StartsWith("PlaceSetting_", System.StringComparison.Ordinal) ||
                    n.StartsWith("Placemat_", System.StringComparison.Ordinal) ||
                    n.StartsWith("TableNumber", System.StringComparison.Ordinal) ||
                    n.StartsWith("Dish_", System.StringComparison.Ordinal))
                {
                    return true;
                }
                if (current.GetComponent<VillaDelChef.Cooking.DishInstance>() != null ||
                    current.GetComponent<SurfaceSlotItem>() != null)
                {
                    return true;
                }
                current = current.parent;
            }
            return false;
        }

        private static SpriteRenderer FindKitchenVisualRenderer(Transform hostTransform)
        {
            Transform visualChild = hostTransform.Find("KitchenVisual");
            if (visualChild != null)
            {
                SpriteRenderer sr = visualChild.GetComponent<SpriteRenderer>();
                if (sr != null) return sr;
            }
            return null;
        }

        private static Bounds TransformSpriteBounds(Transform t, Bounds localBounds)
        {
            Vector3 center = t.TransformPoint(localBounds.center);
            Vector3 extents = localBounds.extents;
            Vector3 lossy = t.lossyScale;
            Vector3 worldSize = new Vector3(
                Mathf.Abs(extents.x * 2f * lossy.x),
                Mathf.Abs(extents.y * 2f * lossy.y),
                Mathf.Abs(extents.z * 2f * lossy.z));
            return new Bounds(center, worldSize);
        }
    }
}
