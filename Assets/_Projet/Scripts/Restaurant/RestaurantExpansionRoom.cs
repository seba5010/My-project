using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// R1C / R37: Controlador de habitación interior de expansión pegada a los muros de 02_Restaurant.
    /// - Mientras no esté comprada: bloquea el paso con muro sellado (lockedDoorBlocker),
    ///   oculta la puerta interior abierta (openDoorVisual) y desactiva el paso por la puerta.
    /// - Al comprarse (ExpansionManager / GameEvents.OnExpansionUnlocked): abre la puerta interior,
    ///   habilita el paso limpio a través del muro compartido sin alterar la jerarquía R18 y
    ///   actualiza los límites dinámicos de CameraController2D.
    /// </summary>
    public class RestaurantExpansionRoom : MonoBehaviour
    {
        [Header("Expansion Identity")]
        public string expansionID;
        public Rect roomBounds;
        [Tooltip("Nombre del muro estructural R18 compartido con el restaurante (Wall_Left, Wall_Top_Left, Wall_Right).")]
        public string sharedWallName;

        [Header("Door & Lock References")]
        [Tooltip("Bloqueador sólido (muro sellado + puerta cerrada + BoxCollider2D) activo mientras la habitación está cerrada.")]
        public GameObject lockedDoorBlocker;
        [Tooltip("Visual de puerta interior abierta, activo solo cuando la habitación está comprada.")]
        public GameObject openDoorVisual;
        [Tooltip("Trigger de paso en la puerta abierta para permitir al jugador cruzar el muro compartido.")]
        public BoxCollider2D openDoorTrigger;

        [Header("Interior Lock/Unlock Visuals")]
        [Tooltip("Sombreado/cierre visual interior (no parche negro plano) activo mientras la habitación está bloqueada.")]
        public GameObject lockedInteriorOverlay;
        [Tooltip("Mobiliario interior coherente de la habitación, activo al desbloquearla.")]
        public GameObject unlockedInteriorGroup;
        // Mantener activos los colisionadores y el registro de cultivos durante el bloqueo.
        public SpriteRenderer[] hiddenWhileLocked = new SpriteRenderer[0];

        [SerializeField] private bool isUnlocked;

        private const float DynamicSyncIntervalSeconds = 0.5f;
        private Collider2D cachedSharedWallCollider;
        private readonly Dictionary<Renderer, bool> previousRendererForceOff = new Dictionary<Renderer, bool>();
        private readonly Dictionary<Canvas, bool> previousCanvasEnabled = new Dictionary<Canvas, bool>();
        private float nextDynamicSyncTime;

        public bool IsUnlocked => isUnlocked;
        public Rect RoomBounds => roomBounds;

        private void OnEnable()
        {
            GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
        }

        private void Start()
        {
            bool unlocked = IsPurchasedInRuntime();
            ApplyLockState(unlocked, notifyCamera: true);
        }

        private void LateUpdate()
        {
            if (isUnlocked) return;
            if (Time.unscaledTime < nextDynamicSyncTime) return;
            nextDynamicSyncTime = Time.unscaledTime + DynamicSyncIntervalSeconds;
            RefreshLockedVisibility();
        }

        private void OnTransformChildrenChanged()
        {
            if (!isUnlocked)
            {
                RefreshLockedVisibility();
            }
        }

        private bool IsPurchasedInRuntime()
        {
            if (string.IsNullOrEmpty(expansionID)) return isUnlocked;

            var expManager = ExpansionManager.Instance;
            if (expManager != null && expManager.IsExpansionUnlocked(expansionID))
                return true;

            var saveManagerRef = Save.SaveManager.ExistingInstance;
            var save = saveManagerRef != null ? saveManagerRef.CurrentSave : null;
            if (save != null && save.unlockedExpansions != null &&
                save.unlockedExpansions.Exists(id => string.Equals(id, expansionID, StringComparison.OrdinalIgnoreCase)))
                return true;

            // Si existen gestores en runtime, ellos son la fuente de verdad (evita puerta abierta sin comprar).
            if (expManager != null || save != null)
                return false;

            return isUnlocked;
        }

        private void HandleExpansionUnlocked(ExpansionSO exp)
        {
            if (exp == null || string.IsNullOrEmpty(expansionID)) return;
            if (!string.Equals(exp.expansionID, expansionID, StringComparison.OrdinalIgnoreCase)) return;

            ApplyLockState(true, notifyCamera: true);
        }

        /// <summary>
        /// Aplica el estado visual y físico (cerrada vs. puerta interior abierta) de la habitación.
        /// </summary>
        public void ApplyLockState(bool unlocked, bool notifyCamera = true)
        {
            isUnlocked = unlocked;

            if (lockedDoorBlocker != null)
            {
                lockedDoorBlocker.SetActive(!unlocked);
                // El muro del restaurante ya cubre el vano: el sello solo aporta la colisión.
                // Su dibujo sobresalía del muro y se veía como un letrero vacío.
                foreach (var seal in lockedDoorBlocker.GetComponentsInChildren<SpriteRenderer>(true))
                    seal.enabled = false;
            }

            if (openDoorVisual != null)
                openDoorVisual.SetActive(unlocked);

            if (openDoorTrigger != null)
                openDoorTrigger.enabled = unlocked;

            if (lockedInteriorOverlay != null)
                lockedInteriorOverlay.SetActive(!unlocked);

            if (unlockedInteriorGroup != null)
                unlockedInteriorGroup.SetActive(unlocked);

            if (unlocked)
            {
                RestoreHiddenVisuals();
                if (hiddenWhileLocked != null)
                {
                    for (int i = 0; i < hiddenWhileLocked.Length; i++)
                    {
                        if (hiddenWhileLocked[i] != null)
                        {
                            hiddenWhileLocked[i].enabled = true;
                            hiddenWhileLocked[i].forceRenderingOff = false;
                        }
                    }
                }
                UnblockDoorwayGridCells();
            }
            else
            {
                RefreshLockedVisibility();
                nextDynamicSyncTime = Time.unscaledTime + DynamicSyncIntervalSeconds;
            }

            if (notifyCamera && CameraController2D.Instance != null)
            {
                CameraController2D.Instance.RefreshInteriorRoomBounds();
            }
        }

        /// <summary>
        /// Oculta el dibujo de todos los renderers y canvases de mundo que pertenecen a esta sala
        /// (hijos propios y objetos dentro de roomBounds) sin desactivar GameObjects, colisionadores ni scripts.
        /// </summary>
        public void RefreshLockedVisibility()
        {
            if (isUnlocked) return;

            if (hiddenWhileLocked != null)
            {
                for (int i = 0; i < hiddenWhileLocked.Length; i++)
                {
                    if (hiddenWhileLocked[i] != null)
                    {
                        hiddenWhileLocked[i].enabled = false;
                        HideRenderer(hiddenWhileLocked[i]);
                    }
                }
            }

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && !IsProtectedFromRoomHiding(r.transform, isRoomChild: true))
                    HideRenderer(r);
            }

            foreach (Canvas c in GetComponentsInChildren<Canvas>(true))
            {
                if (c != null && c.renderMode == RenderMode.WorldSpace && !IsProtectedFromRoomHiding(c.transform, isRoomChild: true))
                    HideWorldCanvas(c);
            }

            if (roomBounds.width > 0f && roomBounds.height > 0f)
            {
                CropPlot[] plots = FindObjectsByType<CropPlot>(FindObjectsInactive.Include);
                for (int i = 0; i < plots.Length; i++)
                {
                    CropPlot plot = plots[i];
                    if (plot == null) continue;
                    Vector2 plotCenter = GetTransformCenter(plot.transform, plot.plotBaseRenderer);
                    if (!IsPointInRoomBounds(plotCenter)) continue;
                    if (IsProtectedFromRoomHiding(plot.transform, isRoomChild: false)) continue;

                    foreach (Renderer r in plot.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r != null && !IsProtectedFromRoomHiding(r.transform, isRoomChild: false))
                            HideRenderer(r);
                    }
                    foreach (Canvas c in plot.GetComponentsInChildren<Canvas>(true))
                    {
                        if (c != null && c.renderMode == RenderMode.WorldSpace && !IsProtectedFromRoomHiding(c.transform, isRoomChild: false))
                            HideWorldCanvas(c);
                    }
                }

                Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include);
                for (int i = 0; i < allRenderers.Length; i++)
                {
                    Renderer r = allRenderers[i];
                    if (r == null) continue;
                    if (previousRendererForceOff.ContainsKey(r))
                    {
                        r.forceRenderingOff = true;
                        continue;
                    }
                    if (IsProtectedFromRoomHiding(r.transform, isRoomChild: false)) continue;
                    if (IsPointInRoomBounds(GetRendererCenter(r)))
                        HideRenderer(r);
                }

                Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                for (int i = 0; i < allCanvases.Length; i++)
                {
                    Canvas c = allCanvases[i];
                    if (c == null || c.renderMode != RenderMode.WorldSpace) continue;
                    if (previousCanvasEnabled.ContainsKey(c))
                    {
                        c.enabled = false;
                        continue;
                    }
                    if (IsProtectedFromRoomHiding(c.transform, isRoomChild: false)) continue;
                    if (IsPointInRoomBounds(c.transform.position))
                        HideWorldCanvas(c);
                }
            }
        }

        private void HideRenderer(Renderer r)
        {
            if (r == null) return;
            if (!previousRendererForceOff.ContainsKey(r))
            {
                previousRendererForceOff[r] = r.forceRenderingOff;
            }
            r.forceRenderingOff = true;
        }

        private void HideWorldCanvas(Canvas c)
        {
            if (c == null) return;
            if (!previousCanvasEnabled.ContainsKey(c))
            {
                previousCanvasEnabled[c] = c.enabled;
            }
            c.enabled = false;
        }

        private void RestoreHiddenVisuals()
        {
            foreach (var kvp in previousRendererForceOff)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.forceRenderingOff = kvp.Value;
                }
            }
            previousRendererForceOff.Clear();

            foreach (var kvp in previousCanvasEnabled)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.enabled = kvp.Value;
                }
            }
            previousCanvasEnabled.Clear();
        }

        private bool IsPointInRoomBounds(Vector2 point)
        {
            return point.x >= roomBounds.xMin && point.x <= roomBounds.xMax
                && point.y >= roomBounds.yMin && point.y <= roomBounds.yMax;
        }

        private static bool Has2DBounds(Renderer r)
        {
            if (r == null) return false;
            Vector3 size = r.bounds.size;
            return size.x > 0.0001f || size.y > 0.0001f;
        }

        private static Vector2 GetRendererCenter(Renderer r)
        {
            if (Has2DBounds(r))
                return r.bounds.center;
            return r.transform.position;
        }

        private static Vector2 GetTransformCenter(Transform t, Renderer primaryRenderer)
        {
            if (Has2DBounds(primaryRenderer))
                return primaryRenderer.bounds.center;
            return t.position;
        }

        private bool IsProtectedFromRoomHiding(Transform t, bool isRoomChild)
        {
            Transform cur = t;
            while (cur != null)
            {
                if (cur.CompareTag("Player") || cur.GetComponent<VillaDelChef.Characters.PlayerController>() != null)
                    return true;

                if (IsExpansionSignTransform(cur))
                    return true;

                if (!isRoomChild)
                {
                    if (IsBaseBuildingStructure(cur))
                        return true;

                    RestaurantExpansionRoom otherRoom = cur.GetComponent<RestaurantExpansionRoom>();
                    if (otherRoom != null && otherRoom != this)
                        return true;
                }

                cur = cur.parent;
            }
            return false;
        }

        private static bool IsExpansionSignTransform(Transform t)
        {
            if (t.name.IndexOf("ExpansionSign", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            Component[] components = t.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component c = components[i];
                if (c != null && c.GetType().Name.IndexOf("ExpansionSign", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private bool IsBaseBuildingStructure(Transform t)
        {
            string n = t.name;
            if (!string.IsNullOrEmpty(sharedWallName) && string.Equals(n, sharedWallName, StringComparison.OrdinalIgnoreCase))
                return true;

            return n.StartsWith("Wall_Left", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith("Wall_Right", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith("Wall_Top", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith("Wall_Bottom", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "Floor_Dining", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "Floor_Kitchen", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "Floor_Base", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "BaseWalls", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "Walls", StringComparison.OrdinalIgnoreCase);
        }

        private void UnblockDoorwayGridCells()
        {
            if (GridManager.Instance == null || openDoorTrigger == null) return;

            Vector3 worldCenter = openDoorTrigger.transform.TransformPoint(openDoorTrigger.offset);
            Vector3 lossy = openDoorTrigger.transform.lossyScale;
            Vector2 halfSize = new Vector2(
                Mathf.Abs(openDoorTrigger.size.x * lossy.x) * 0.5f,
                Mathf.Abs(openDoorTrigger.size.y * lossy.y) * 0.5f);

            if (halfSize.x <= 0.01f || halfSize.y <= 0.01f) return;

            Vector2Int minCell = GridManager.Instance.WorldToGrid(new Vector3(worldCenter.x - halfSize.x, worldCenter.y - halfSize.y, 0f));
            Vector2Int maxCell = GridManager.Instance.WorldToGrid(new Vector3(worldCenter.x + halfSize.x, worldCenter.y + halfSize.y, 0f));

            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    GridCell cell = GridManager.Instance.GetCell(x, y);
                    if (cell != null && cell.isStaticObstacle && cell.occupyingObject == null)
                    {
                        GridManager.Instance.UnblockDoorwayCell(x, y);
                    }
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isUnlocked || other == null) return;
            if (!IsPlayerCollider(other)) return;

            Collider2D wallCol = ResolveSharedWallCollider();
            if (wallCol != null)
            {
                Physics2D.IgnoreCollision(other, wallCol, true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null) return;
            if (!IsPlayerCollider(other)) return;

            Collider2D wallCol = ResolveSharedWallCollider();
            if (wallCol != null)
            {
                Physics2D.IgnoreCollision(other, wallCol, false);
            }
        }

        private Collider2D ResolveSharedWallCollider()
        {
            if (cachedSharedWallCollider != null) return cachedSharedWallCollider;
            if (string.IsNullOrEmpty(sharedWallName)) return null;

            GameObject wallGO = GameObject.Find(sharedWallName);
            if (wallGO != null)
            {
                cachedSharedWallCollider = wallGO.GetComponent<Collider2D>();
            }
            return cachedSharedWallCollider;
        }

        private static bool IsPlayerCollider(Collider2D col)
        {
            if (col == null) return false;
            if (col.CompareTag("Player")) return true;
            return col.GetComponentInParent<VillaDelChef.Characters.PlayerController>() != null;
        }
    }
}
