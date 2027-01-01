using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building
{
    public static class KitchenModuleRules
    {
        /// <summary>Altura de encimera compartida por todos los muebles bajos, en celdas.</summary>
        public const float CounterTopHeight = 1.45f;
        /// <summary>Tope de altura para muebles altos (refrigerador), en celdas.</summary>
        public const float TallModuleHeight = 1.95f;
        /// <summary>Altura de un aparato pequeÃ±o apoyado en una encimera, en celdas.</summary>
        public const float CounterApplianceHeight = 0.62f;
        /// <summary>Alto canonico de una puerta interior, en celdas: una celda de ancho y dos de alto.</summary>
        public const float DoorHeightCells = 2f;

        private static string ID(FurnitureSO f) => (f.furnitureID ?? "").ToLowerInvariant();
        public static bool IsDoor(FurnitureSO f) => f != null && (ID(f).Contains("door") || ID(f).Contains("puerta"));
        public static bool IsKitchen(FurnitureSO f) => f != null && (IsCounterAppliance(f) || f.workSurfaceSlots > 0 || !string.IsNullOrEmpty(f.kitchenUtility) || f.category == FurnitureCategory.Cocina || f.category == FurnitureCategory.EstacionCrafting || f.category == FurnitureCategory.MesaEntrega || ID(f).Contains("door_kitchen"));
        public static bool IsTall(FurnitureSO f) => f != null && (ID(f).Contains("refrigerador") || ID(f).Contains("fridge"));
        public static bool IsCountertop(FurnitureSO f)
        {
            if (f == null) return false; string id = ID(f);
            return f.requiresWorkSurface || id.Contains("procesador") || id.Contains("molino") || id.Contains("frascos") || id.Contains("ingredient_containers") || id.Contains("especiero") || id.Contains("tostadora") || id.Contains("cafetera") || id.Contains("hervidor") || id.Contains("batidora") || id.Contains("juguera") || id.Contains("licuadora") || id.Contains("microondas") ||
                f.useExplicitCraftStation && (f.craftStationType == CraftingStationType.Batidora || f.craftStationType == CraftingStationType.Juguera);
        }

        /// <summary>
        /// Aparato pequeÃ±o que debe vivir APOYADO sobre una encimera (microondas, procesador,
        /// molino, frascos, batidora...), no como mueble exento que llega al piso.
        /// </summary>
        public static bool IsCounterAppliance(FurnitureSO f)
        {
            return IsCountertop(f);
        }

        /// <summary>
        /// TamaÃ±o de mundo uniforme del sprite de un mÃ³dulo de cocina. La altura manda para que
        /// todos los muebles bajos compartan la misma lÃ­nea de encimera; el ancho nunca excede
        /// la huella en celdas. Los aparatos de encimera se dibujan chicos y apoyados.
        /// </summary>
        public static Vector2 ComputeModuleSize(FurnitureSO f, Bounds spriteBounds, int footprintWidthCells, float cell, bool mounted)
        {
            if (f == null || spriteBounds.size.x <= 0.0001f || spriteBounds.size.y <= 0.0001f) return Vector2.zero;
            if (cell <= 0.0001f) cell = 1f;

            float aspect = spriteBounds.size.x / spriteBounds.size.y;
            float maxWidth = Mathf.Max(0.25f, footprintWidthCells * cell);

            if (mounted) return FitToBox(aspect, cell * 0.78f, cell * 0.78f);
            if (IsCounterAppliance(f)) return FitToBox(aspect, maxWidth * 0.85f, cell * CounterApplianceHeight);
            if (IsTall(f)) return FitToBox(aspect, maxWidth, cell * TallModuleHeight);
            return FitToBox(aspect, maxWidth, cell * CounterTopHeight);
        }

        private static Vector2 FitToBox(float aspect, float maxWidth, float maxHeight)
        {
            if (aspect <= 0.0001f) return new Vector2(maxWidth, maxHeight);
            float height = Mathf.Min(maxHeight, maxWidth / aspect);
            return new Vector2(height * aspect, height);
        }

        /// <summary>
        /// Escala uniforme para una puerta: como maximo una celda de ancho y
        /// <see cref="DoorHeightCells"/> celdas de alto, conservando la proporcion del sprite.
        /// Se usa tanto en la generacion como en la reparacion de 02_Restaurant para que la
        /// puerta de vaiven no invada los muebles de la cocina.
        /// </summary>
        public static float ComputeDoorScale(Bounds spriteBounds, float cell)
        {
            if (spriteBounds.size.x <= 0.0001f || spriteBounds.size.y <= 0.0001f) return 1f;
            if (cell <= 0.0001f) cell = 1f;
            return Mathf.Min(cell / spriteBounds.size.x, cell * DoorHeightCells / spriteBounds.size.y);
        }
        public static Vector2Int Dimensions(FurnitureSO f)
        {
            if (f == null) return Vector2Int.one;
            if (!IsKitchen(f) || !f.useKitchenModules) return new Vector2Int(Mathf.Max(1, f.sizeX), Mathf.Max(1, f.sizeY));
            if (f.kitchenModuleWidth > 0) return new Vector2Int(f.kitchenModuleWidth, Mathf.Max(1, f.kitchenModuleDepth));
            if (f.category == FurnitureCategory.MesaEntrega) return new Vector2Int(3, 1);
            string id = ID(f);
            if (IsCountertop(f) || id.Contains("congelador") || id.Contains("freidora")) return Vector2Int.one;
            if (f.category == FurnitureCategory.EstacionCrafting && !id.Contains("amasado")) return Vector2Int.one;
            return new Vector2Int(Mathf.Max(2, f.sizeX), Mathf.Max(1, f.sizeY));
        }
    }

    // Only the visual child is scaled. Actor roots, furniture colliders and navigation use grid units.
    // Original textures, PPU and ScriptableObject sprite links remain intact.
    [ExecuteAlways, DisallowMultipleComponent]
    public class KitchenFurniturePresentation : MonoBehaviour
    {
        private GridObject gridObject;
        private FurnitureSO data;
        private int previewRotation;
        private SpriteRenderer source, visual, support;
        private FurnitureSO supportData;
        private string JoinSuffix { get; set; } = "solo";
        private bool showPreviewSurface = true;
        private Vector2Int previewSurfaceSize = new Vector2Int(2, 1);
        private Vector3 previewSurfaceOffset;

        private bool hasSnapshot;
        private FurnitureSO snapData;
        private int snapRotation;
        private GridObject snapHost;
        private int snapHostRot;
        private int snapSlot;
        private Vector3 snapLossyScale;
        private Sprite snapSprite;
        private bool snapFlipX;
        private bool snapFlipY;
        private Color snapColor;
        private int snapSortLayer;
        private int snapSortOrder;
        private int snapHostOrder;
        private bool snapShowPreview;
        private Vector2Int snapPreviewSize;
        private Vector3 snapPreviewOffset;
        private float snapCellSize;

        public void PreviewSurface(bool visible, Vector2Int size, Vector3 offset)
        { showPreviewSurface = visible; previewSurfaceSize = size; previewSurfaceOffset = offset; hasSnapshot = false; Refresh(); }

        public void MarkDirty() => hasSnapshot = false;

        private GameObject visualRoot;
        private static readonly System.Collections.Generic.Dictionary<Sprite, Bounds> spriteBounds = new System.Collections.Generic.Dictionary<Sprite, Bounds>();
        private static Bounds VisibleBounds(Sprite sprite)
        {
            if (spriteBounds.TryGetValue(sprite, out var bounds)) return bounds;
            var vertices = sprite.vertices;
            bounds = sprite.bounds;
            if (vertices.Length > 0)
            {
                bounds = new Bounds(vertices[0], Vector3.zero);
                foreach (var v in vertices) bounds.Encapsulate(v);
            }
            spriteBounds[sprite] = bounds; return bounds;
        }
        public static void Ensure(GridObject obj) => Ensure(obj, null);

        internal static void Ensure(GridObject obj, string suffix)
        {
            if (obj == null || !KitchenModuleRules.IsKitchen(obj.furnitureData) || !obj.furnitureData.useKitchenModules) return;
            var p = obj.GetComponent<KitchenFurniturePresentation>();
            if (p == null) p = obj.gameObject.AddComponent<KitchenFurniturePresentation>();
            if (suffix != null) p.JoinSuffix = suffix;
            p.gridObject = obj; p.data = obj.furnitureData; p.hasSnapshot = false; p.Refresh();
        }
        public static void EnsurePreview(GameObject root, FurnitureSO furniture, int rotation)
        {
            if (root == null || !KitchenModuleRules.IsKitchen(furniture) || !furniture.useKitchenModules) return;
            var p = root.GetComponent<KitchenFurniturePresentation>();
            if (p == null) p = root.AddComponent<KitchenFurniturePresentation>();
            p.data = furniture; p.previewRotation = rotation; p.hasSnapshot = false; p.Refresh();
        }
        public bool TryGetSurfaceAnchor(int slot, int capacity, out Vector3 anchor)
        {
            RefreshIfDirty(); anchor = transform.position;
            if (visual == null || !visual.enabled || visual.sprite == null) return false;
            var bounds = visual.bounds;
            bool vertical = gridObject != null && gridObject.rotationDegrees % 180 != 0;
            int direction = gridObject != null ? gridObject.rotationDegrees : previewRotation;
            float place = (slot + 0.5f) / Mathf.Max(1, capacity) - 0.5f;
            // Existing front, back and side sprites have different aspect ratios.
            // Project onto the rendered tabletop after fitting instead of assuming a fixed world height.
            float inset = direction == 0 ? 0.12f : 0.28f;
            anchor = new Vector3(bounds.center.x + (vertical ? 0 : place * bounds.size.x * 0.9f),
                bounds.max.y - bounds.size.y * inset + (vertical ? place * bounds.size.y * 0.5f : 0), transform.position.z);
            // Los tramos abiertos no tienen z?calo. Sus bounds cambian, la superficie no.
            if (vertical && KitchenModuleJoin.HasColumn(data.furnitureID))
            {
                float unit = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;
                anchor.y = transform.position.y + (KitchenModuleJoin.Lip - 0.25f +
                    place * gridObject.CurrentSizeY) * unit;
            }
            if (direction == 0 && source != null && (restFront != null ? restFront : visual.sprite) != source.sprite)
            {
                float cell = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;
                anchor.y = transform.position.y + (KitchenRunContinuity.SupportHeight -
                    KitchenRunContinuity.CounterSurfaceInset - 0.5f) * cell;
            }
            return true;
        }
        private void OnEnable() { gridObject = GetComponent<GridObject>(); if (gridObject != null) data = gridObject.furnitureData; hasSnapshot = false; }
        private SpriteRenderer pot;
        private CookingStation stove;
        private ApplianceWorkstation appliance;
        private static Sprite[] potFrames;

        public static int PotFrame(StationState state, float seconds)
        {
            if (state != StationState.Cooking && state != StationState.Burnt) return 0;
            return (state == StationState.Burnt ? 9 : 1) + Mathf.FloorToInt(seconds * 9f) % 8;
        }

        private void LateUpdate()
        {
            if (gridObject != null) data = gridObject.furnitureData;
            if (data != null) RefreshIfDirty();
            if (pot != null && pot.enabled) UpdatePot();
            if (restFront != null && visual != null && visual.enabled) UpdateMotion(Time.time);
        }

        private Sprite restFront;
        private Sprite[] motionFrames;
        private string motionKey;

        private void BindMotion(int rotation)
        {
            restFront = null;
            if (rotation != 0 || gridObject == null) return;
            string id = data.furnitureID;
            string key;
            switch (id)
            {
                case "station_freidora":
                case "station_fregadero":
                case "station_horno_industrial":
                case "grill_01":
                    key = id + "_" + JoinSuffix;
                    if (visual.sprite.name != key) return;
                    break;
                case "station_molino":
                case "station_procesador":
                    key = id;
                    break;
                default: return;
            }
            if (motionKey != key)
            {
                motionKey = key;
                motionFrames = Resources.LoadAll<Sprite>("Furniture/KitchenMotion/" + key);
                System.Array.Sort(motionFrames, (a,b) => string.CompareOrdinal(a.name, b.name));
            }
            if (motionFrames.Length != 8) return;
            stove = GetComponent<CookingStation>();
            appliance = GetComponent<ApplianceWorkstation>();
            restFront = visual.sprite;
            UpdateMotion(Time.time);
        }

        private void UpdateMotion(float seconds)
        {
            var state = stove != null ? stove.State : appliance != null ? appliance.State : StationState.Idle;
            int frame = state == StationState.Cooking ? PotFrame(state, seconds) : 0;
            var next = frame == 0 ? restFront : motionFrames[frame - 1];
            if (visual.sprite != next) visual.sprite = next;
        }

        private void UpdatePot()
        {
            var state = stove != null ? stove.State : appliance != null ? appliance.State : StationState.Idle;
            var next = potFrames[PotFrame(state, Time.time)];
            if (pot.sprite != next) pot.sprite = next;
        }

        public static bool IsLegacyUtensil(string propName) =>
            propName == "Prop_CookingPot" || propName == "Prop_Prep_CuttingBoard" || propName == "Prop_Prep_ChefKnife";

        private void RefreshUtensils(bool front)
        {
            bool gas = data.furnitureID == "stove_01";
            if (pot != null) pot.enabled = false;
            if (!gas && data.furnitureID != "station_mesaamasado") return;
            if (gas && front)
            {
                if (potFrames == null || potFrames.Length != 17 || potFrames[0] == null)
                {
                    potFrames = Resources.LoadAll<Sprite>("Furniture/Unidos/stove_01/olla");
                    System.Array.Sort(potFrames, (a,b) => string.CompareOrdinal(a.name, b.name));
                }
                if (potFrames.Length != 17) return;
                if (pot == null)
                {
                    pot = new GameObject("Olla", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                    pot.transform.SetParent(visual.transform, false);
                }
                stove = GetComponent<CookingStation>();
                appliance = GetComponent<ApplianceWorkstation>();
                pot.enabled = true;
                pot.transform.localPosition = new Vector3(-13, 19, 0) / 32f;
                pot.sortingLayerID = visual.sortingLayerID;
                pot.sortingOrder = Mathf.Min(8, visual.sortingOrder + 1);
                pot.sharedMaterial = visual.sharedMaterial;
                pot.color = visual.color;
                UpdatePot();
            }
            // Conservar los sockets y sus ocupantes funcionales de partidas anteriores.
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (IsLegacyUtensil(sr.name))
                    sr.forceRenderingOff = true;
        }

        private void RefreshIfDirty()
        {
            if (data == null) return;
            if (!data.useKitchenModules)
            {
                if (hasSnapshot && snapData == data) return;
                Refresh();
                hasSnapshot = true;
                snapData = data;
                return;
            }

            if (source == null) source = GetComponent<SpriteRenderer>();
            if (source == null) source = GetComponentInChildren<SpriteRenderer>();
            if (source == null || source.sprite == null) return;

            int rotation = gridObject != null ? gridObject.rotationDegrees : previewRotation;
            GridObject host = gridObject != null ? gridObject.SurfaceHost : null;
            int hostRot = host != null ? host.rotationDegrees : 0;
            int slot = gridObject != null ? gridObject.SurfaceSlot : 0;
            Vector3 lossy = transform.lossyScale;
            float cell = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;

            if (hasSnapshot && visualRoot != null && visual != null && visual.enabled &&
                snapData == data && snapRotation == rotation && snapHost == host && snapHostRot == hostRot && snapSlot == slot && snapHostOrder == HostOrder(host) &&
                snapLossyScale == lossy && snapSprite == source.sprite && snapFlipX == source.flipX && snapFlipY == source.flipY &&
                snapColor == source.color && snapSortLayer == source.sortingLayerID && snapSortOrder == source.sortingOrder &&
                snapShowPreview == showPreviewSurface && snapPreviewSize == previewSurfaceSize && snapPreviewOffset == previewSurfaceOffset &&
                Mathf.Approximately(snapCellSize, cell))
            {
                return;
            }

            Refresh();

            hasSnapshot = true;
            snapData = data;
            snapRotation = rotation;
            snapHost = host;
            snapHostRot = hostRot;
            snapHostOrder = HostOrder(host);
            snapSlot = slot;
            snapLossyScale = lossy;
            snapSprite = source.sprite;
            snapFlipX = source.flipX;
            snapFlipY = source.flipY;
            snapColor = source.color;
            snapSortLayer = source.sortingLayerID;
            snapSortOrder = source.sortingOrder;
            snapShowPreview = showPreviewSurface;
            snapPreviewSize = previewSurfaceSize;
            snapPreviewOffset = previewSurfaceOffset;
            snapCellSize = cell;
        }

        private SpriteRenderer prepBoard, prepLip;

        // En kitchen_worktop_der la tabla y el cuchillo son parte del PNG. Reutilizar
        // filas 5..14 (incluida la sombra) en 2..11 y continuar el canto desde la izquierda.
        private void RefreshPrepBoard()
        {
            Sprite steel = visual.sprite;
            if (gridObject == null || gridObject.gridPosition != KitchenLayoutPlan.PositionOf("kitchen_worktop") ||
                steel.name != "kitchen_worktop_der" || steel.packed || steel.rect.size != new Vector2(64, 44) ||
                visual.flipX || visual.flipY) return;

            void Place(ref SpriteRenderer part, string label, Rect rect, int targetY)
            {
                if (part == null)
                {
                    part = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                    part.transform.SetParent(visual.transform, false);
                    rect.position += steel.rect.position;
                    part.sprite = Sprite.Create(steel.texture, rect, Vector2.zero, steel.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    part.sprite.hideFlags = HideFlags.DontSave;
                    part.transform.localPosition = (new Vector2(9, targetY) - steel.pivot) / steel.pixelsPerUnit;
                    part.transform.localScale = new Vector3(24f / rect.width, 1, 1);
                }
                part.enabled = true;
                part.sharedMaterial = visual.sharedMaterial;
                part.color = visual.color;
                part.sortingLayerID = visual.sortingLayerID;
                part.sortingOrder = visual.sortingOrder + 1;
            }

            // Sprite.Create mide desde abajo.
            Place(ref prepBoard, "TablaConCuchillo", new Rect(9, 29, 24, 10), 32);
            Place(ref prepLip, "CantoAcero", new Rect(0, 29, 8, 3), 29);
        }

        private static int HostOrder(GridObject host)
        {
            if (host == null) return int.MinValue / 2;
            var presentation = host.GetComponent<KitchenFurniturePresentation>();
            var renderer = presentation != null && presentation.visual != null
                ? presentation.visual : host.GetComponentInChildren<SpriteRenderer>();
            return renderer != null ? renderer.sortingOrder : int.MinValue / 2;
        }

        private void HidePrepBoard()
        {
            if (prepBoard != null) prepBoard.enabled = false;
            if (prepLip != null) prepLip.enabled = false;
        }

        public void Refresh()
        {
            HidePrepBoard();
            if (data == null) return;
            if (!data.useKitchenModules) { if (source != null) source.enabled = true; if (visual != null) visual.enabled = false; if (support != null) support.enabled = false; return; }
            if (source == null) source = GetComponent<SpriteRenderer>();
            if (source == null) source = GetComponentInChildren<SpriteRenderer>();
            if (source == null || source.sprite == null) return;
            if (visualRoot == null)
            {
                visualRoot = new GameObject("KitchenVisual", typeof(SpriteRenderer)); visualRoot.hideFlags = HideFlags.DontSave;
                visualRoot.transform.SetParent(transform, false); visual = visualRoot.GetComponent<SpriteRenderer>();
            }
            source.enabled = false;
            calibratedVisual = null;
            var dims = KitchenModuleRules.Dimensions(data); int rotation = gridObject != null ? gridObject.rotationDegrees : previewRotation;
            int width = rotation % 180 == 0 ? dims.x : dims.y, depth = rotation % 180 == 0 ? dims.y : dims.x;
            float cell = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;
            bool top = KitchenModuleRules.IsCountertop(data);
            bool mounted = gridObject != null ? (gridObject.SurfaceHost != null || gridObject.SocketSurfaceHost != null) : top;
            visual.enabled = true; visual.sprite = source.sprite; visual.flipX = source.flipX; visual.flipY = source.flipY; visual.color = source.color;
            visual.sortingLayerID = source.sortingLayerID; visual.sortingOrder = source.sortingOrder + (top ? 1 : 0); visual.sharedMaterial = source.sharedMaterial;
            if (mounted && gridObject != null && gridObject.SurfaceHost != null && gridObject.SurfaceHost.rotationDegrees % 180 != 0)
                visual.sortingOrder += gridObject.SurfaceHost.Capacity - 1 - gridObject.SurfaceSlot;
            // El mesón creado por código se dibuja en 10 y el aparato de la escena en 3: sin esto
            // el molino y el procesador quedaban detrás de la cubierta. +2 deja abajo la tabla.
            if (mounted && gridObject != null && gridObject.SurfaceHost != null)
                visual.sortingOrder = Mathf.Max(visual.sortingOrder, HostOrder(gridObject.SurfaceHost) + 2);
            Vector2 moduleSize = KitchenModuleRules.ComputeModuleSize(data, VisibleBounds(source.sprite), width, cell, mounted);
            if (mounted && gridObject != null && gridObject.SurfaceHost != null && gridObject.SurfaceHost.Capacity > 1)
            {
                var surface = gridObject.SurfaceHost;
                var gap = surface.Anchor(1) - surface.Anchor(0);
                float ratio = Mathf.Max(Mathf.Abs(gap.x) / moduleSize.x, Mathf.Abs(gap.y) / moduleSize.y);
                moduleSize *= Mathf.Min(1f, ratio * 0.95f);
            }
            Fit(visual, moduleSize.x, moduleSize.y, mounted ? 0 : (-depth * 0.5f + (top ? 0.93f : 0.02f)) * cell);
            bool sideways = rotation == 90 || rotation == 270;
            bool counterStation = !mounted && (rotation == 0 || sideways) && gridObject != null &&
                (data.furnitureID == "station_microondas" || data.furnitureID == "station_molino" ||
                 data.furnitureID == "station_procesador");
            float topY = 0f;
            // La base visible se apoya en el borde frontal de la cubierta, no en el borde
            // trasero pegado a la pared (media celda mas arriba).
            bool needsWorktop = counterStation && (sideways || !KitchenRunContinuity.TryGetCounterSurface(transform.position, out topY));
            if (counterStation)
            {
                float bottom = needsWorktop
                    ? (KitchenRunContinuity.SupportHeight - 0.5f - KitchenRunContinuity.CounterSurfaceInset) * cell
                    : topY - transform.position.y;
                visual.sortingOrder = source.sortingOrder + 1;
                Fit(visual, moduleSize.x, moduleSize.y, bottom);
                if (!sideways) FitFront(visual, width * cell, cell, bottom);
            }
            else if (!mounted && sideways && (KitchenModuleJoin.HasColumn(data.furnitureID) ||
                     data.furnitureID == "station_horno" || data.furnitureID == "station_horno_stone" ||
                     data.furnitureID == "station_refrigerador"))
            {
                visual.sprite = KitchenModuleJoin.Side(data.furnitureID, rotation, JoinSuffix, source.sprite);
                KitchenModuleJoin.Fit(visual, width * cell, cell, (KitchenModuleJoin.Foot - depth * .5f) * cell, 0);
            }
            else if (!mounted && rotation == 0)
            {
                float bottom = (-depth * 0.5f + KitchenModuleJoin.Foot) * cell;
                visual.sprite = KitchenModuleJoin.Resolve(data.furnitureID, JoinSuffix, source.sprite);
                if (visual.sprite != source.sprite)
                    KitchenModuleJoin.Fit(visual, width * cell, cell, bottom, 0);
                else
                    FitFront(visual, width * cell, cell, bottom);
            }
            BindMotion(rotation);
            if (rotation == 0 && !mounted && data.furnitureID == "kitchen_worktop") RefreshPrepBoard();
            RefreshUtensils(rotation == 0 && !mounted);
            if (data.furnitureID == "stove_01" && gridObject != null &&
                TryGetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>(out var socketHost))
                socketHost.RefreshSocketPositions(false);
            if (needsWorktop || (top && gridObject == null && showPreviewSurface))
            {
                if (support == null) { var go = new GameObject("Worktop", typeof(SpriteRenderer)); go.hideFlags = HideFlags.DontSave; go.transform.SetParent(transform, false); support = go.GetComponent<SpriteRenderer>(); }
                if (supportData == null) supportData = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
                if (supportData != null) { support.sprite = supportData.GetDirectionalSprite(rotation, out bool flip); support.flipX = flip; }
                support.enabled = support.sprite != null; support.color = source.color; support.sortingLayerID = source.sortingLayerID; support.sortingOrder = source.sortingOrder;
                Fit(support, previewSurfaceSize.x * cell * 0.9f, cell * 1.55f, -previewSurfaceSize.y * cell * 0.5f + cell * 0.06f + previewSurfaceOffset.y);
                if (needsWorktop)
                {
                    Sprite original = support.sprite;
                    support.sprite = sideways ? KitchenModuleJoin.Side("kitchen_worktop_compact", rotation, "solo", original) : KitchenModuleJoin.Resolve("kitchen_worktop", "solo", original);
                    if (support.sprite != original)
                        KitchenModuleJoin.Fit(support, cell, cell, (KitchenModuleJoin.Foot - 0.5f) * cell, 0);
                    else FitFront(support, cell, cell, -0.44f * cell);
                }
                else
                    support.transform.localPosition += new Vector3(previewSurfaceOffset.x / Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x)), 0, 0);
            }
            else if (support != null) support.enabled = false;
            if (gridObject != null)
            {
                var box = GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    var scale = transform.lossyScale;
                    box.isTrigger = mounted; // Mounted colliders are click targets, not extra floor obstacles.
                    if (mounted)
                    {
                        box.size = new Vector2(0.7f * cell / Mathf.Abs(scale.x), 0.7f * cell / Mathf.Abs(scale.y));
                        box.offset = new Vector2(0, 0.35f * cell / Mathf.Abs(scale.y));
                    }
                    else
                    {
                        // Collider sólido casi del tamaño de la casilla: bloquea atravesar el mueble
                        // pero deja un margen pequeño para no trabar al jugador en bordes.
                        float colWidth = width * cell * 0.9f;
                        float colHeight = depth * cell * 0.9f;
                        box.size = new Vector2(colWidth / Mathf.Max(0.001f, Mathf.Abs(scale.x)), colHeight / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
                        box.offset = Vector2.zero;
                    }
                }
            }
        }
        // Caja opaca del arte frontal en pÃƒÂ­xeles desde arriba. No depende de la malla de importaciÃƒÂ³n.
        private SpriteRenderer calibratedVisual;
        private Rect calibratedInk;

        // FitFront ajusta la tinta, pero Renderer.bounds incluye el margen transparente.
        public static Bounds DrawingBounds(SpriteRenderer renderer)
        {
            var presentation = renderer.GetComponentInParent<KitchenFurniturePresentation>();
            if (presentation == null || renderer != presentation.calibratedVisual) return renderer.bounds;
            var sprite = renderer.sprite;
            var ink = presentation.calibratedInk;
            float unit = 1f / sprite.pixelsPerUnit;
            Vector3 center = new Vector3((ink.center.x - sprite.pivot.x) * (renderer.flipX ? -1 : 1),
                sprite.rect.height - ink.center.y - sprite.pivot.y, 0) * unit;
            var scale = renderer.transform.lossyScale;
            return new Bounds(renderer.transform.TransformPoint(center),
                new Vector3(ink.width * Mathf.Abs(scale.x), ink.height * Mathf.Abs(scale.y), 0) * unit);
        }

        private void FitFront(SpriteRenderer sr, float width, float cell, float bottom)
        {
            if (sr.sprite == null) return;
            const float counter = KitchenModuleRules.CounterTopHeight - 0.06f;
            Rect ink;
            float height;
            switch (sr.sprite.name)
            {
                case "station_mesaamasado": ink = new Rect(7,16,50,46); height = counter; break;
                case "station_prep_table_steel": ink = new Rect(2,7,45,25); height = counter; break;
                case "station_sink_double": ink = new Rect(1,3,47,45); height = counter + 0.35f; break;
                case "station_procesador":
                case "station_molino":
                    ink = sr.sprite.name == "station_molino" ? new Rect(12,6,46,56) : new Rect(13,3,39,59);
                    height = KitchenModuleRules.CounterApplianceHeight;
                    width = height * cell * ink.width / ink.height;
                    break;
                case "station_microwave":
                    ink = new Rect(10,14,44,40); height = KitchenModuleRules.CounterApplianceHeight;
                    width = height * cell * ink.width / ink.height;
                    break;
                case "counter_delivery": ink = new Rect(1,1,46,31); height = counter; break;
                case "station_grill_iron": ink = new Rect(8,6,56,57); height = counter; break;
                case "station_oven_stone": ink = new Rect(8,0,52,63); height = counter + 0.35f; break;
                case "station_freezer": ink = new Rect(10,16,45,45); height = counter; break;
                case "station_refrigerator_tall":
                    ink = new Rect(12,13,40,51); height = KitchenModuleRules.TallModuleHeight - 0.06f; break;
                case "station_stove_pro": ink = new Rect(10,13,45,43); height = counter; break;
                case "station_oven_industrial": ink = new Rect(10,18,44,45); height = counter; break;
                case "station_fryer_basket": ink = new Rect(1,4,31,44); height = counter + 0.13f; break;
                default: return;
            }
            if (sr == visual)
            {
                calibratedVisual = sr;
                calibratedInk = ink;
            }
            float dx = width * 0.985f / ink.width;
            float dy = height * cell / ink.height;
            var parent = transform.lossyScale;
            float sx = Mathf.Max(0.001f, Mathf.Abs(parent.x));
            float sy = Mathf.Max(0.001f, Mathf.Abs(parent.y));
            var sprite = sr.sprite;
            sr.transform.localScale = new Vector3(dx * sprite.pixelsPerUnit / sx, dy * sprite.pixelsPerUnit / sy, 1);
            float cx = (sprite.pivot.x - ink.center.x) * (sr.flipX ? -1 : 1);
            sr.transform.localPosition = new Vector3(cx * dx / sx,
                (bottom + (sprite.pivot.y - sprite.rect.height + ink.yMax) * dy) / sy, 0);
        }

        private void Fit(SpriteRenderer renderer, float width, float height, float bottom)
        {
            if (renderer == null || renderer.sprite == null) return;
            Bounds b = VisibleBounds(renderer.sprite); float scale = Mathf.Min(width / Mathf.Max(0.001f, b.size.x), height / Mathf.Max(0.001f, b.size.y));
            var parentScale = transform.lossyScale; float sx = Mathf.Max(0.001f, Mathf.Abs(parentScale.x)), sy = Mathf.Max(0.001f, Mathf.Abs(parentScale.y));
            renderer.transform.localScale = new Vector3(scale / sx, scale / sy, 1);
            renderer.transform.localPosition = new Vector3(-b.center.x * scale / sx, (bottom - b.min.y * scale) / sy, 0);
            renderer.transform.localRotation = Quaternion.identity;
        }
        private void OnDisable() { HidePrepBoard(); if (pot != null) pot.enabled = false; if (source != null) source.enabled = true; if (visual != null) visual.enabled = false; if (support != null) support.enabled = false; }
        private void OnDestroy()
        {
            foreach (var part in new[] { prepBoard, prepLip })
                if (part != null && part.sprite != null)
                {
                    if (Application.isPlaying) Destroy(part.sprite);
                    else DestroyImmediate(part.sprite);
                }
            if (source != null) source.enabled = true;
            if (visualRoot != null) { if (Application.isPlaying) Destroy(visualRoot); else DestroyImmediate(visualRoot); }
            if (support != null) { if (Application.isPlaying) Destroy(support.gameObject); else DestroyImmediate(support.gameObject); }
        }
    }
}
