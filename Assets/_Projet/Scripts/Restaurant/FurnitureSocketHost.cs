using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Metadatos livianos para objetos genéricos (ingredientes, utensilios, props) colocados
    /// sobre un slot de superficie (FurnitureSocketHost) para persistencia SaveManager.
    /// Nunca agrega Collider2D ni altera la grilla.
    /// </summary>
    public class SurfaceSlotItem : MonoBehaviour
    {
        public string itemKind = "Prop"; // "Dish", "Ingredient", "Prop"
        public string itemID = "";
        public string spriteResourcePath = "";
    }

    /// <summary>
    /// Sistema único de slots de superficie estilo Los Sims (VDC-K2 / K4 / K5).
    /// Administra ranuras (slots) hijas sobre cualquier mueble o estación (mesas, mesones,
    /// mesa de picar, mostrador, estaciones de cocina, estantes).
    /// Los objetos colocados encajan en una ranura libre con localPosition exacta y orden de capas fijo,
    /// sin agregar Collider2D ni alterar el collider o GridObject del mueble anfitrión.
    /// </summary>
    [DisallowMultipleComponent]
    public class FurnitureSocketHost : MonoBehaviour
    {
        public const string AutoSocketId = "Cubierta_Auto";
        public const string SocketPrefix = "Socket_";

        [Header("Definición de Sockets (opcional; si está vacía hereda de FurnitureSO/StationSO o K1)")]
        public List<FurnitureSocket> sockets = new List<FurnitureSocket>();

        [Tooltip("Margen vertical usado al generar el socket automático 'Cubierta_Auto' (respaldo K1).")]
        [Min(0f)]
        public float autoTopMargin = 0.22f;

        private sealed class SocketSlotState
        {
            public FurnitureSocket Definition;
            public Transform SocketTransform;
            public GameObject Occupant;
            public readonly List<GameObject> HiddenDecorations = new List<GameObject>();
            public bool IsAuto;
        }

        private readonly List<SocketSlotState> _slots = new List<SocketSlotState>();
        private readonly Dictionary<string, SocketSlotState> _slotsById = new Dictionary<string, SocketSlotState>(StringComparer.Ordinal);
        private readonly Dictionary<Transform, string> _idByTransform = new Dictionary<Transform, string>();
        private int _currentRotationDegrees;
        private bool _initialized;
        private bool _hasRestoredFromSave;

        public int CurrentRotationDegrees => _currentRotationDegrees;
        public int SlotCount
        {
            get
            {
                if (!_initialized) EnsureSockets(allowPresentationRefresh: false);
                return _slots.Count;
            }
        }

        private void Awake()
        {
            SyncRotationFromGridObject();
            EnsureSockets(allowPresentationRefresh: true);
        }

        private void OnEnable()
        {
            SyncRotationFromGridObject();
            EnsureSockets(allowPresentationRefresh: true);
        }

        private void Start()
        {
            TryRestoreFromSaveManager();
        }

        private void SyncRotationFromGridObject()
        {
            GridObject gridObj = GetComponent<GridObject>();
            if (gridObj != null)
            {
                _currentRotationDegrees = NormalizeRotation(gridObj.rotationDegrees);
            }
        }

        private static int NormalizeRotation(int degrees)
        {
            return ((degrees % 360) + 360) % 360;
        }

        private List<FurnitureSocket> ResolveEffectiveDefinitions(out bool isAutoFallback)
        {
            if (sockets != null && sockets.Count > 0)
            {
                isAutoFallback = false;
                return sockets;
            }

            GridObject gridObj = GetComponent<GridObject>();
            if (gridObj != null && gridObj.furnitureData != null &&
                gridObj.furnitureData.sockets != null && gridObj.furnitureData.sockets.Count > 0)
            {
                isAutoFallback = false;
                return gridObj.furnitureData.sockets;
            }

            CookingStation station = GetComponent<CookingStation>();
            if (station != null && station.stationData != null &&
                station.stationData.sockets != null && station.stationData.sockets.Count > 0)
            {
                isAutoFallback = false;
                return station.stationData.sockets;
            }

            isAutoFallback = true;
            return null;
        }

        /// <summary>
        /// Crea o sincroniza los Transforms hijos Socket_&lt;id&gt; y actualiza sus posiciones relativas
        /// al renderer visible del mueble.
        /// </summary>
        public void EnsureSockets(bool allowPresentationRefresh = false)
        {
            var previousStates = new Dictionary<string, SocketSlotState>(_slotsById, StringComparer.Ordinal);
            _slots.Clear();
            _slotsById.Clear();
            _idByTransform.Clear();

            List<FurnitureSocket> definitions = ResolveEffectiveDefinitions(out bool isAutoFallback);

            if (isAutoFallback)
            {
                var autoDef = new FurnitureSocket(AutoSocketId, SocketKind.Cubierta, Vector2.zero, 1);
                RegisterOrReuseSlot(autoDef, isAuto: true, previousStates);
            }
            else
            {
                for (int i = 0; i < definitions.Count; i++)
                {
                    FurnitureSocket def = definitions[i];
                    if (def == null) continue;

                    string id = string.IsNullOrWhiteSpace(def.id) ? $"socket_{i}" : def.id.Trim();
                    if (_slotsById.ContainsKey(id)) continue;

                    var normalizedDef = new FurnitureSocket(id, def.kind, def.localPos, Mathf.Max(1, def.sortingOffset));
                    RegisterOrReuseSlot(normalizedDef, isAuto: false, previousStates);
                }

                if (_slots.Count == 0)
                {
                    var autoDef = new FurnitureSocket(AutoSocketId, SocketKind.Cubierta, Vector2.zero, 1);
                    RegisterOrReuseSlot(autoDef, isAuto: true, previousStates);
                }
            }

            _initialized = true;
            RefreshSocketPositions(allowPresentationRefresh);
        }

        private void RegisterOrReuseSlot(
            FurnitureSocket def,
            bool isAuto,
            Dictionary<string, SocketSlotState> previousStates)
        {
            string childName = SocketPrefix + def.id;
            Transform child = transform.Find(childName);
            if (child == null)
            {
                GameObject socketGo = new GameObject(childName);
                child = socketGo.transform;
                child.SetParent(transform, false);
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
            }

            SocketSlotState state;
            if (previousStates.TryGetValue(def.id, out SocketSlotState prev))
            {
                state = prev;
                state.Definition = def;
                state.SocketTransform = child;
                state.IsAuto = isAuto;
            }
            else
            {
                state = new SocketSlotState
                {
                    Definition = def,
                    SocketTransform = child,
                    IsAuto = isAuto
                };
            }

            _slots.Add(state);
            _slotsById[def.id] = state;
            _idByTransform[child] = def.id;
        }

        /// <summary>
        /// Recalcula las posiciones mundiales de cada socket relativo al renderer visible del mueble
        /// y actualiza el sortingOrder de los props decorativos hijos.
        /// </summary>
        public void RefreshSocketPositions(bool allowPresentationRefresh = false)
        {
            if (!_initialized)
            {
                EnsureSockets(allowPresentationRefresh);
                return;
            }

            KitchenSurfaceAnchor.TryResolveHostVisual(
                transform,
                allowPresentationRefresh,
                out Bounds visualBounds,
                out int hostSortingOrder,
                out int hostSortingLayerID);

            bool mirrorX = NormalizeRotation(_currentRotationDegrees) == 270;

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                if (slot.SocketTransform == null) continue;

                Vector3 worldPos;
                if (slot.IsAuto)
                {
                    float surfaceY = visualBounds.max.y - Mathf.Max(0f, autoTopMargin);
                    worldPos = new Vector3(visualBounds.center.x, surfaceY, transform.position.z);
                }
                else
                {
                    float offsetX = mirrorX ? -slot.Definition.localPos.x : slot.Definition.localPos.x;
                    float offsetY = slot.Definition.localPos.y;
                    worldPos = new Vector3(
                        visualBounds.center.x + offsetX,
                        visualBounds.center.y + offsetY,
                        transform.position.z);
                }

                slot.SocketTransform.position = worldPos;
                slot.SocketTransform.localRotation = Quaternion.identity;

                ApplySortingToDecorativeChildren(slot, hostSortingOrder, hostSortingLayerID);
            }
        }

        private static void ApplySortingToDecorativeChildren(SocketSlotState slot, int hostSortingOrder, int hostSortingLayerID)
        {
            if (slot.SocketTransform == null) return;

            int targetOrder = hostSortingOrder + Mathf.Max(1, slot.Definition.sortingOffset);
            for (int c = 0; c < slot.SocketTransform.childCount; c++)
            {
                Transform child = slot.SocketTransform.GetChild(c);
                if (child == null) continue;
                if (slot.Occupant != null && child.gameObject == slot.Occupant) continue;

                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingLayerID = hostSortingLayerID;
                    sr.sortingOrder = targetOrder;
                }
            }
        }

        /// <summary>
        /// Notificado desde GridObject.ApplyRotationVisuals para recalcular los sockets
        /// aplicando espejo en X cuando la rotación es 270°.
        /// </summary>
        public void ApplyRotation(int rotationDegrees)
        {
            _currentRotationDegrees = NormalizeRotation(rotationDegrees);
            if (!_initialized)
            {
                EnsureSockets(allowPresentationRefresh: false);
            }
            else
            {
                RefreshSocketPositions(allowPresentationRefresh: false);
            }
        }

        /// <summary>
        /// Devuelve el Transform del socket con el id especificado, o null si no existe.
        /// </summary>
        public Transform GetSocket(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            return _slotsById.TryGetValue(id, out SocketSlotState slot) ? slot.SocketTransform : null;
        }

        /// <summary>
        /// Devuelve el primer socket libre del SocketKind indicado, o null si todos están ocupados
        /// o no existe ninguno de ese tipo.
        /// </summary>
        public Transform GetFreeSocket(SocketKind kind)
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                if (slot.Definition.kind != kind) continue;

                CleanupDestroyedOccupant(slot);
                if (slot.Occupant == null && slot.SocketTransform != null)
                {
                    return slot.SocketTransform;
                }
            }

            return null;
        }

        /// <summary>
        /// Devuelve el Transform del socket libre más cercano a referenceWorldPos del SocketKind indicado,
        /// o null si todos los sockets de ese tipo están ocupados o no existe ninguno.
        /// </summary>
        public Transform GetClosestFreeSocket(SocketKind kind, Vector3 referenceWorldPos)
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            Transform best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                if (slot.Definition.kind != kind) continue;

                CleanupDestroyedOccupant(slot);
                if (slot.Occupant != null || slot.SocketTransform == null) continue;

                Vector3 p = slot.SocketTransform.position;
                float dx = p.x - referenceWorldPos.x;
                float dy = p.y - referenceWorldPos.y;
                float distSq = dx * dx + dy * dy;
                if (distSq < bestDistSq - 0.00001f)
                {
                    bestDistSq = distSq;
                    best = slot.SocketTransform;
                }
            }

            return best;
        }

        /// <summary>
        /// Coloca un objeto en el slot libre más cercano del SocketKind indicado.
        /// El objeto queda como hijo del slot con localPosition exacta (0,0,0), orden de capas fijo
        /// y sin agregar Collider2D ni modificar el mueble anfitrión. Devuelve null si no hay slot libre.
        /// </summary>
        public Transform Place(GameObject obj, SocketKind kind)
        {
            if (obj == null) return null;
            return Place(obj, kind, obj.transform.position, Vector3.zero, null);
        }

        /// <summary>
        /// Sobrecarga de Place con posición de referencia, desplazamiento local opcional y override de sortingOrder.
        /// </summary>
        public Transform Place(
            GameObject obj,
            SocketKind kind,
            Vector3 referenceWorldPos,
            Vector3 localOffset = default,
            int? sortingOrderOverride = null)
        {
            if (obj == null) return null;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            // Si ya ocupa un slot en este host, devolver ese mismo slot de forma idempotente
            if (TryGetOccupantSocketId(obj, out string existingId) && _slotsById.TryGetValue(existingId, out SocketSlotState existingSlot))
            {
                return PlaceInSlot(existingId, obj, localOffset, sortingOrderOverride);
            }

            Transform freeSocket = GetClosestFreeSocket(kind, referenceWorldPos);
            if (freeSocket == null || !TryGetSocketId(freeSocket, out string slotId))
                return null;

            return PlaceInSlot(slotId, obj, localOffset, sortingOrderOverride);
        }

        /// <summary>
        /// Coloca un objeto en el slot con el id especificado, emparentándolo con localPosition exacta
        /// y aplicando el orden de capas fijo del slot. Devuelve null si el slot no existe o ya está ocupado por otro objeto.
        /// </summary>
        public Transform PlaceInSlot(
            string slotId,
            GameObject obj,
            Vector3 localOffset = default,
            int? sortingOrderOverride = null)
        {
            if (string.IsNullOrEmpty(slotId) || obj == null) return null;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            if (!_slotsById.TryGetValue(slotId, out SocketSlotState slot) || slot.SocketTransform == null)
                return null;

            if (!Occupy(slotId, obj))
                return null;

            obj.transform.SetParent(slot.SocketTransform, false);
            obj.transform.localPosition = localOffset;
            obj.transform.localRotation = Quaternion.identity;

            ApplySlotSortingToOccupant(slot, obj, sortingOrderOverride);
            SaveManager.ExistingInstance?.MarkDirty();
            return slot.SocketTransform;
        }

        private void ApplySlotSortingToOccupant(SocketSlotState slot, GameObject obj, int? sortingOrderOverride)
        {
            if (slot == null || obj == null) return;

            TryGetHostVisualSorting(out int hostSortOrder, out int hostSortLayerID);
            int targetOrder = sortingOrderOverride.HasValue
                ? sortingOrderOverride.Value
                : hostSortOrder + Mathf.Max(1, slot.Definition.sortingOffset);

            DishInstance dish = obj.GetComponent<DishInstance>();
            SpriteRenderer primarySr = (dish != null && dish.dishRenderer != null)
                ? dish.dishRenderer
                : obj.GetComponent<SpriteRenderer>();

            if (primarySr != null)
            {
                primarySr.sortingLayerID = hostSortLayerID;
                primarySr.sortingOrder = targetOrder;
            }

            SpriteRenderer[] childRenderers = obj.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < childRenderers.Length; i++)
            {
                SpriteRenderer cr = childRenderers[i];
                if (cr == null || cr == primarySr) continue;
                cr.sortingLayerID = hostSortLayerID;
                cr.sortingOrder = targetOrder + 1;
            }
        }

        /// <summary>
        /// Retira un objeto colocado en este host, libera su slot, restaura props decorativos ocultos
        /// y lo desvincula del Transform del slot sin destruirlo.
        /// </summary>
        public bool Remove(GameObject obj)
        {
            if (obj == null) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                if (slot.Occupant == obj)
                {
                    slot.Occupant = null;
                    if (obj.transform.parent == slot.SocketTransform && (!Application.isPlaying || obj.scene.isLoaded))
                    {
                        obj.transform.SetParent(null, true);
                    }
                    RestoreHiddenDecorations(slot);
                    SaveManager.ExistingInstance?.MarkDirty();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Retira el objeto actual del slot con el id indicado y libera la ranura.
        /// </summary>
        public bool Remove(string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            if (!_slotsById.TryGetValue(slotId, out SocketSlotState slot))
                return false;

            CleanupDestroyedOccupant(slot);
            GameObject occupant = slot.Occupant;
            if (occupant == null)
                return false;

            slot.Occupant = null;
            if (occupant.transform.parent == slot.SocketTransform && (!Application.isPlaying || occupant.scene.isLoaded))
            {
                occupant.transform.SetParent(null, true);
            }
            RestoreHiddenDecorations(slot);
            SaveManager.ExistingInstance?.MarkDirty();
            return true;
        }

        /// <summary>
        /// Devuelve true si todos los slots de la superficie están ocupados.
        /// </summary>
        public bool IsFull()
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);
            if (_slots.Count == 0) return true;

            for (int i = 0; i < _slots.Count; i++)
            {
                CleanupDestroyedOccupant(_slots[i]);
                if (_slots[i].Occupant == null)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Devuelve true si todos los slots del SocketKind indicado están ocupados (o no hay slots de ese tipo).
        /// </summary>
        public bool IsFull(SocketKind kind)
        {
            return GetFreeSocket(kind) == null;
        }

        public int GetFreeSlotCount(SocketKind kind)
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);
            int count = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Definition.kind != kind) continue;
                CleanupDestroyedOccupant(_slots[i]);
                if (_slots[i].Occupant == null) count++;
            }
            return count;
        }

        public int GetOccupiedSlotCount()
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);
            int count = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                CleanupDestroyedOccupant(_slots[i]);
                if (_slots[i].Occupant != null) count++;
            }
            return count;
        }

        public GameObject GetOccupant(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);
            if (!_slotsById.TryGetValue(id, out SocketSlotState slot)) return null;
            CleanupDestroyedOccupant(slot);
            return slot.Occupant;
        }

        public bool TryGetOccupantSocketId(GameObject obj, out string slotId)
        {
            slotId = null;
            if (obj == null) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            for (int i = 0; i < _slots.Count; i++)
            {
                CleanupDestroyedOccupant(_slots[i]);
                if (_slots[i].Occupant == obj)
                {
                    slotId = _slots[i].Definition.id;
                    return true;
                }
            }
            return false;
        }

        public List<string> GetSlotIds()
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);
            var ids = new List<string>(_slots.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                ids.Add(_slots[i].Definition.id);
            }
            return ids;
        }

        /// <summary>
        /// Ocupa el socket con el objeto real dado. Oculta (SetActive(false)) cualquier prop decorativo
        /// hijo de ese socket mientras esté ocupado.
        /// </summary>
        public bool Occupy(string id, GameObject item)
        {
            if (string.IsNullOrEmpty(id) || item == null) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            if (!_slotsById.TryGetValue(id, out SocketSlotState slot) || slot.SocketTransform == null)
                return false;

            CleanupDestroyedOccupant(slot);

            if (slot.Occupant != null && slot.Occupant != item)
                return false;

            slot.Occupant = item;

            for (int c = 0; c < slot.SocketTransform.childCount; c++)
            {
                Transform child = slot.SocketTransform.GetChild(c);
                if (child == null || child.gameObject == item) continue;

                if (child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(false);
                    if (!slot.HiddenDecorations.Contains(child.gameObject))
                    {
                        slot.HiddenDecorations.Add(child.gameObject);
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Libera el socket especificado y restaura los props decorativos ocultos al ocuparlo.
        /// </summary>
        public void Release(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            if (!_slotsById.TryGetValue(id, out SocketSlotState slot))
                return;

            slot.Occupant = null;
            RestoreHiddenDecorations(slot);
        }

        /// <summary>
        /// Libera el socket actualmente ocupado por el GameObject indicado.
        /// </summary>
        public bool ReleaseItem(GameObject item)
        {
            if (item == null || !_initialized) return false;

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                if (slot.Occupant == item)
                {
                    slot.Occupant = null;
                    RestoreHiddenDecorations(slot);
                    return true;
                }
            }

            return false;
        }

        public bool IsOccupied(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            if (!_slotsById.TryGetValue(id, out SocketSlotState slot))
                return false;

            CleanupDestroyedOccupant(slot);
            return slot.Occupant != null;
        }

        public bool TryGetSocketId(Transform socketTransform, out string id)
        {
            id = null;
            if (socketTransform == null) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            return _idByTransform.TryGetValue(socketTransform, out id);
        }

        /// <summary>
        /// Emparenta un prop decorativo bajo el socket indicado, manteniendo localPosition = 0
        /// y aplicando sortingOrder = mueble + sortingOffset.
        /// </summary>
        public bool AttachDecorativeProp(string socketId, GameObject prop, bool applySorting = true)
        {
            if (string.IsNullOrEmpty(socketId) || prop == null) return false;
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            if (!_slotsById.TryGetValue(socketId, out SocketSlotState slot) || slot.SocketTransform == null)
                return false;

            prop.transform.SetParent(slot.SocketTransform, false);
            prop.transform.localPosition = Vector3.zero;
            prop.transform.localRotation = Quaternion.identity;

            if (applySorting && TryGetHostVisualSorting(out int hostSortOrder, out int hostSortLayerID))
            {
                SpriteRenderer sr = prop.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingLayerID = hostSortLayerID;
                    sr.sortingOrder = hostSortOrder + Mathf.Max(1, slot.Definition.sortingOffset);
                }
            }

            CleanupDestroyedOccupant(slot);
            if (slot.Occupant != null && slot.Occupant != prop)
            {
                prop.SetActive(false);
                if (!slot.HiddenDecorations.Contains(prop))
                {
                    slot.HiddenDecorations.Add(prop);
                }
            }

            return true;
        }

        public bool TryGetHostVisualSorting(out int hostSortingOrder, out int hostSortingLayerID)
        {
            return KitchenSurfaceAnchor.TryResolveHostVisual(
                transform,
                allowPresentationRefresh: false,
                out _,
                out hostSortingOrder,
                out hostSortingLayerID);
        }

        private static void CleanupDestroyedOccupant(SocketSlotState slot)
        {
            if (slot.Occupant == null && slot.HiddenDecorations.Count > 0)
            {
                RestoreHiddenDecorations(slot);
            }
        }

        private static void RestoreHiddenDecorations(SocketSlotState slot)
        {
            for (int i = 0; i < slot.HiddenDecorations.Count; i++)
            {
                GameObject deco = slot.HiddenDecorations[i];
                if (deco != null)
                {
                    deco.SetActive(true);
                }
            }
            slot.HiddenDecorations.Clear();
        }

        // =========================================================================
        // PERSISTENCIA GENERALIZADA DE SLOTS DE SUPERFICIE (SaveManager / R19)
        // =========================================================================

        private bool IsManagedByDedicatedPersistence()
        {
            // Table usa tableServings (K4) y DeliveryCounter usa deliveryCounterDishes (F13)
            return GetComponent<Table>() != null || GetComponent<DeliveryCounter>() != null;
        }

        public SurfaceSlotHostSaveEntry PopulateSurfaceSlotsSaveEntry()
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            GridObject gridObj = GetComponent<GridObject>();
            var entry = new SurfaceSlotHostSaveEntry
            {
                hostInstanceID = gridObj != null ? (gridObj.instanceID ?? "") : "",
                hostName = gameObject.name ?? "",
                gridX = gridObj != null ? gridObj.gridPosition.x : Mathf.RoundToInt(transform.position.x),
                gridY = gridObj != null ? gridObj.gridPosition.y : Mathf.RoundToInt(transform.position.y),
                slots = new List<SurfaceSlotItemSaveEntry>()
            };

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                CleanupDestroyedOccupant(slot);
                if (slot.Occupant == null) continue;

                DishInstance dish = slot.Occupant.GetComponent<DishInstance>();
                SurfaceSlotItem meta = slot.Occupant.GetComponent<SurfaceSlotItem>();

                if (dish != null)
                {
                    entry.slots.Add(new SurfaceSlotItemSaveEntry
                    {
                        slotId = slot.Definition.id ?? "",
                        itemKind = "Dish",
                        itemID = dish.recipeData != null ? dish.recipeData.recipeID : (meta != null ? meta.itemID : slot.Occupant.name),
                        appliedDressingID = dish.appliedDressing != null ? dish.appliedDressing.ingredientID : "",
                        heatLevel = dish.heatLevel,
                        spriteResourcePath = meta != null ? (meta.spriteResourcePath ?? "") : ""
                    });
                }
                else if (meta != null)
                {
                    entry.slots.Add(new SurfaceSlotItemSaveEntry
                    {
                        slotId = slot.Definition.id ?? "",
                        itemKind = string.IsNullOrEmpty(meta.itemKind) ? "Prop" : meta.itemKind,
                        itemID = string.IsNullOrEmpty(meta.itemID) ? slot.Occupant.name : meta.itemID,
                        spriteResourcePath = meta.spriteResourcePath ?? ""
                    });
                }
                else
                {
                    entry.slots.Add(new SurfaceSlotItemSaveEntry
                    {
                        slotId = slot.Definition.id ?? "",
                        itemKind = "Prop",
                        itemID = slot.Occupant.name ?? ""
                    });
                }
            }

            return entry;
        }

        public void ClearAllPlacedOccupants()
        {
            if (!_initialized) EnsureSockets(allowPresentationRefresh: false);

            for (int i = 0; i < _slots.Count; i++)
            {
                SocketSlotState slot = _slots[i];
                GameObject occ = slot.Occupant;
                slot.Occupant = null;
                if (occ != null)
                {
                    if (Application.isPlaying) Destroy(occ);
                    else DestroyImmediate(occ);
                }
                RestoreHiddenDecorations(slot);
            }
        }

        public void RestoreSurfaceSlotsFromEntry(SurfaceSlotHostSaveEntry entry)
        {
            if (entry == null) return;
            EnsureSockets(allowPresentationRefresh: false);
            ClearAllPlacedOccupants();

            if (entry.slots != null)
            {
                for (int i = 0; i < entry.slots.Count; i++)
                {
                    SurfaceSlotItemSaveEntry itemEntry = entry.slots[i];
                    if (itemEntry == null || string.IsNullOrEmpty(itemEntry.slotId)) continue;
                    if (!_slotsById.ContainsKey(itemEntry.slotId)) continue;

                    GameObject restored = InstantiateRestoredSlotItem(itemEntry);
                    if (restored != null)
                    {
                        PlaceInSlot(itemEntry.slotId, restored, Vector3.zero, null);
                    }
                }
            }

            _hasRestoredFromSave = true;
        }

        private static GameObject InstantiateRestoredSlotItem(SurfaceSlotItemSaveEntry itemEntry)
        {
            if (itemEntry == null) return null;

            if (string.Equals(itemEntry.itemKind, "Dish", StringComparison.OrdinalIgnoreCase))
            {
                RecipeSO recipe = !string.IsNullOrEmpty(itemEntry.itemID)
                    ? Resources.Load<RecipeSO>($"Recipes/{itemEntry.itemID}")
                    : null;

                string goName = recipe != null ? $"Dish_{recipe.recipeName}" : $"Dish_{itemEntry.itemID}";
                GameObject dishGo = new GameObject(goName);
                DishInstance dish = dishGo.AddComponent<DishInstance>();
                if (recipe != null)
                {
                    dish.Setup(recipe);
                }
                else
                {
                    dish.dishRenderer = dishGo.AddComponent<SpriteRenderer>();
                }

                if (!string.IsNullOrEmpty(itemEntry.appliedDressingID))
                {
                    IngredientSO dressing = Resources.Load<IngredientSO>($"Ingredients/{itemEntry.appliedDressingID}");
                    if (dressing != null) dish.ApplyDressing(dressing);
                }
                dish.heatLevel = itemEntry.heatLevel;

                SurfaceSlotItem dishMeta = dishGo.AddComponent<SurfaceSlotItem>();
                dishMeta.itemKind = "Dish";
                dishMeta.itemID = itemEntry.itemID ?? "";
                dishMeta.spriteResourcePath = itemEntry.spriteResourcePath ?? "";
                return dishGo;
            }

            string objName = !string.IsNullOrEmpty(itemEntry.itemID) ? itemEntry.itemID : "SurfaceItem";
            GameObject go = new GameObject(objName);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();

            Sprite sprite = null;
            if (!string.IsNullOrEmpty(itemEntry.spriteResourcePath))
            {
                sprite = Resources.Load<Sprite>(itemEntry.spriteResourcePath);
            }
            if (sprite == null && string.Equals(itemEntry.itemKind, "Ingredient", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(itemEntry.itemID))
            {
                IngredientSO ing = Resources.Load<IngredientSO>($"Ingredients/{itemEntry.itemID}");
                if (ing != null) sprite = ing.icon;
            }
            sr.sprite = sprite;
            sr.enabled = (sprite != null);

            SurfaceSlotItem meta = go.AddComponent<SurfaceSlotItem>();
            meta.itemKind = string.IsNullOrEmpty(itemEntry.itemKind) ? "Prop" : itemEntry.itemKind;
            meta.itemID = itemEntry.itemID ?? "";
            meta.spriteResourcePath = itemEntry.spriteResourcePath ?? "";
            return go;
        }

        private void TryRestoreFromSaveManager()
        {
            if (_hasRestoredFromSave || IsManagedByDedicatedPersistence()) return;
            SaveManager sm = SaveManager.ExistingInstance;
            if (sm == null || sm.CurrentSave == null || sm.CurrentSave.surfaceSlotHosts == null) return;

            SurfaceSlotHostSaveEntry match = FindMatchingHostEntry(sm.CurrentSave.surfaceSlotHosts, this);
            if (match != null)
            {
                RestoreSurfaceSlotsFromEntry(match);
            }
            else
            {
                _hasRestoredFromSave = true;
            }
        }

        public static void PopulateAllSurfaceSlotsSaveData(SaveData data)
        {
            if (data == null) return;
            if (SaveManager.IsNonRestaurantGameplayScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                return;
            }
            if (data.surfaceSlotHosts == null)
            {
                data.surfaceSlotHosts = new List<SurfaceSlotHostSaveEntry>();
            }
            data.surfaceSlotHosts.Clear();

#if UNITY_6000_0_OR_NEWER
            FurnitureSocketHost[] hosts = FindObjectsByType<FurnitureSocketHost>();
#elif UNITY_2023_1_OR_NEWER
            FurnitureSocketHost[] hosts = FindObjectsByType<FurnitureSocketHost>(FindObjectsSortMode.None);
#else
            FurnitureSocketHost[] hosts = FindObjectsOfType<FurnitureSocketHost>();
#endif
            if (hosts == null) return;

            for (int i = 0; i < hosts.Length; i++)
            {
                FurnitureSocketHost host = hosts[i];
                if (host == null || !host.gameObject.activeInHierarchy) continue;
                if (host.IsManagedByDedicatedPersistence()) continue;

                SurfaceSlotHostSaveEntry entry = host.PopulateSurfaceSlotsSaveEntry();
                if (entry.slots != null && entry.slots.Count > 0)
                {
                    data.surfaceSlotHosts.Add(entry);
                }
            }
        }

        public static void RestoreAllSurfaceSlotsFromSave(SaveData data)
        {
            if (data == null || data.surfaceSlotHosts == null || data.surfaceSlotHosts.Count == 0) return;

#if UNITY_6000_0_OR_NEWER
            FurnitureSocketHost[] hosts = FindObjectsByType<FurnitureSocketHost>();
#elif UNITY_2023_1_OR_NEWER
            FurnitureSocketHost[] hosts = FindObjectsByType<FurnitureSocketHost>(FindObjectsSortMode.None);
#else
            FurnitureSocketHost[] hosts = FindObjectsOfType<FurnitureSocketHost>();
#endif
            if (hosts == null) return;

            for (int i = 0; i < hosts.Length; i++)
            {
                FurnitureSocketHost host = hosts[i];
                if (host == null || !host.gameObject.activeInHierarchy) continue;
                if (host.IsManagedByDedicatedPersistence()) continue;

                SurfaceSlotHostSaveEntry match = FindMatchingHostEntry(data.surfaceSlotHosts, host);
                if (match != null)
                {
                    host.RestoreSurfaceSlotsFromEntry(match);
                }
            }
        }

        private static SurfaceSlotHostSaveEntry FindMatchingHostEntry(List<SurfaceSlotHostSaveEntry> entries, FurnitureSocketHost host)
        {
            if (entries == null || host == null) return null;

            GridObject gridObj = host.GetComponent<GridObject>();
            string instId = gridObj != null ? gridObj.instanceID : null;
            int gx = gridObj != null ? gridObj.gridPosition.x : Mathf.RoundToInt(host.transform.position.x);
            int gy = gridObj != null ? gridObj.gridPosition.y : Mathf.RoundToInt(host.transform.position.y);

            if (!string.IsNullOrEmpty(instId))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e != null && string.Equals(e.hostInstanceID, instId, StringComparison.Ordinal))
                        return e;
                }
            }

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && !string.IsNullOrEmpty(e.hostName) &&
                    string.Equals(e.hostName, host.gameObject.name, StringComparison.Ordinal))
                {
                    return e;
                }
            }

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && e.gridX == gx && e.gridY == gy)
                    return e;
            }

            return null;
        }

        private void OnDrawGizmos()
        {
            DrawSlotGizmosInternal(selected: false);
        }

        private void OnDrawGizmosSelected()
        {
            DrawSlotGizmosInternal(selected: true);
        }

        private void DrawSlotGizmosInternal(bool selected)
        {
            KitchenSurfaceAnchor.TryResolveHostVisual(
                transform,
                allowPresentationRefresh: false,
                out Bounds visualBounds,
                out _,
                out _);

            GridObject gridObj = GetComponent<GridObject>();
            int rot = NormalizeRotation(gridObj != null ? gridObj.rotationDegrees : _currentRotationDegrees);
            bool mirrorX = rot == 270;

            List<FurnitureSocket> definitions = ResolveEffectiveDefinitions(out bool isAutoFallback);
            if (isAutoFallback || definitions == null || definitions.Count == 0)
            {
                float surfaceY = visualBounds.max.y - Mathf.Max(0f, autoTopMargin);
                Vector3 autoPos = new Vector3(visualBounds.center.x, surfaceY, transform.position.z);
                bool occ = _initialized && IsOccupied(AutoSocketId);
                DrawSocketGizmo(autoPos, AutoSocketId, SocketKind.Cubierta, occ, selected);
                return;
            }

            for (int i = 0; i < definitions.Count; i++)
            {
                FurnitureSocket def = definitions[i];
                if (def == null) continue;

                string id = string.IsNullOrWhiteSpace(def.id) ? $"socket_{i}" : def.id.Trim();
                Transform existing = transform.Find(SocketPrefix + id);
                Vector3 pos;
                if (existing != null)
                {
                    pos = existing.position;
                }
                else
                {
                    float offsetX = mirrorX ? -def.localPos.x : def.localPos.x;
                    pos = new Vector3(visualBounds.center.x + offsetX, visualBounds.center.y + def.localPos.y, transform.position.z);
                }

                bool occ = _initialized && IsOccupied(id);
                DrawSocketGizmo(pos, id, def.kind, occ, selected);
            }
        }

        private static void DrawSocketGizmo(Vector3 worldPos, string id, SocketKind kind, bool occupied, bool selected)
        {
            Color color = occupied ? new Color(1f, 0.25f, 0.25f, 1f) : GetGizmoColor(kind);
            if (!selected)
            {
                color.a = 0.35f;
                Gizmos.color = color;
                Gizmos.DrawWireSphere(worldPos, 0.08f);
                return;
            }

            Gizmos.color = color;
            Gizmos.DrawWireSphere(worldPos, 0.12f);
            Gizmos.DrawSphere(worldPos, occupied ? 0.05f : 0.035f);

#if UNITY_EDITOR
            Handles.color = color;
            string label = occupied ? $"{id} [OCC]" : $"{id} ({kind})";
            Handles.Label(worldPos + new Vector3(0.06f, 0.16f, 0f), label);
#endif
        }

        private static Color GetGizmoColor(SocketKind kind)
        {
            switch (kind)
            {
                case SocketKind.Hornilla: return new Color(1f, 0.45f, 0.15f, 1f);
                case SocketKind.Bandeja: return new Color(0.2f, 0.85f, 1f, 1f);
                case SocketKind.Repisa: return new Color(1f, 0.9f, 0.25f, 1f);
                case SocketKind.Cubierta:
                default: return new Color(0.35f, 1f, 0.45f, 1f);
            }
        }
    }
}
