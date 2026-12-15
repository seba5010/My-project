using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building
{
    public static class KitchenModuleRules
    {
        private static string ID(FurnitureSO f) => (f.furnitureID ?? "").ToLowerInvariant();
        public static bool IsDoor(FurnitureSO f) => f != null && (ID(f).Contains("door") || ID(f).Contains("puerta"));
        public static bool IsKitchen(FurnitureSO f) => f != null && (f.workSurfaceSlots > 0 || !string.IsNullOrEmpty(f.kitchenUtility) || f.category == FurnitureCategory.Cocina || f.category == FurnitureCategory.EstacionCrafting || f.category == FurnitureCategory.MesaEntrega || ID(f).Contains("door_kitchen"));
        public static bool IsTall(FurnitureSO f) => f != null && (ID(f).Contains("refrigerador") || ID(f).Contains("fridge"));
        public static bool IsCountertop(FurnitureSO f)
        {
            if (f == null) return false; string id = ID(f);
            return f.requiresWorkSurface || id.Contains("tostadora") || id.Contains("cafetera") || id.Contains("hervidor") || id.Contains("batidora") || id.Contains("juguera") || id.Contains("licuadora") || id.Contains("microondas") ||
                f.useExplicitCraftStation && (f.craftStationType == CraftingStationType.Batidora || f.craftStationType == CraftingStationType.Juguera);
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
            return new Vector2Int(Mathf.Max(2, f.sizeX), Mathf.Max(2, f.sizeY));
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
        public static void Ensure(GridObject obj)
        {
            if (obj == null || !KitchenModuleRules.IsKitchen(obj.furnitureData) || !obj.furnitureData.useKitchenModules) return;
            var p = obj.GetComponent<KitchenFurniturePresentation>();
            if (p == null) p = obj.gameObject.AddComponent<KitchenFurniturePresentation>();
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
            return true;
        }
        private void OnEnable() { gridObject = GetComponent<GridObject>(); if (gridObject != null) data = gridObject.furnitureData; hasSnapshot = false; }
        private void LateUpdate() { if (gridObject != null) data = gridObject.furnitureData; if (data != null) RefreshIfDirty(); }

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
            if (source == null) source = GetComponentsInChildren<SpriteRenderer>().Length > 0 ? GetComponentsInChildren<SpriteRenderer>()[0] : null;
            if (source == null || source.sprite == null) return;

            int rotation = gridObject != null ? gridObject.rotationDegrees : previewRotation;
            GridObject host = gridObject != null ? gridObject.SurfaceHost : null;
            int hostRot = host != null ? host.rotationDegrees : 0;
            int slot = gridObject != null ? gridObject.SurfaceSlot : 0;
            Vector3 lossy = transform.lossyScale;
            float cell = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;

            if (hasSnapshot && visualRoot != null && visual != null && visual.enabled &&
                snapData == data && snapRotation == rotation && snapHost == host && snapHostRot == hostRot && snapSlot == slot &&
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

        public void Refresh()
        {
            if (data == null) return;
            if (!data.useKitchenModules) { if (source != null) source.enabled = true; if (visual != null) visual.enabled = false; if (support != null) support.enabled = false; return; }
            if (source == null) source = GetComponent<SpriteRenderer>();
            if (source == null) source = GetComponentsInChildren<SpriteRenderer>().Length > 0 ? GetComponentsInChildren<SpriteRenderer>()[0] : null;
            if (source == null || source.sprite == null) return;
            if (visualRoot == null)
            {
                visualRoot = new GameObject("KitchenVisual", typeof(SpriteRenderer)); visualRoot.hideFlags = HideFlags.DontSave;
                visualRoot.transform.SetParent(transform, false); visual = visualRoot.GetComponent<SpriteRenderer>();
            }
            source.enabled = false;
            var dims = KitchenModuleRules.Dimensions(data); int rotation = gridObject != null ? gridObject.rotationDegrees : previewRotation;
            int width = rotation % 180 == 0 ? dims.x : dims.y, depth = rotation % 180 == 0 ? dims.y : dims.x;
            float cell = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;
            bool top = KitchenModuleRules.IsCountertop(data);
            bool mounted = gridObject != null ? gridObject.SurfaceHost != null : top;
            visual.enabled = true; visual.sprite = source.sprite; visual.flipX = source.flipX; visual.flipY = source.flipY; visual.color = source.color;
            visual.sortingLayerID = source.sortingLayerID; visual.sortingOrder = source.sortingOrder + (top ? 1 : 0); visual.sharedMaterial = source.sharedMaterial;
            if (mounted && gridObject != null && gridObject.SurfaceHost.rotationDegrees % 180 != 0)
                visual.sortingOrder += gridObject.SurfaceHost.Capacity - 1 - gridObject.SurfaceSlot;
            Fit(visual, (mounted ? 1 : width) * cell * (top ? 0.72f : 0.9f), cell * (top ? 0.8f : KitchenModuleRules.IsTall(data) ? 2.3f : 1.55f), mounted ? 0 : (-depth * 0.5f + (top ? 0.93f : 0.06f)) * cell);
            if (top && gridObject == null && showPreviewSurface)
            {
                if (support == null) { var go = new GameObject("Worktop", typeof(SpriteRenderer)); go.hideFlags = HideFlags.DontSave; go.transform.SetParent(transform, false); support = go.GetComponent<SpriteRenderer>(); }
                if (supportData == null) supportData = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
                if (supportData != null) { support.sprite = supportData.GetDirectionalSprite(rotation, out bool flip); support.flipX = flip; }
                support.enabled = support.sprite != null; support.color = source.color; support.sortingLayerID = source.sortingLayerID; support.sortingOrder = source.sortingOrder;
                Fit(support, previewSurfaceSize.x * cell * 0.9f, cell * 1.55f, -previewSurfaceSize.y * cell * 0.5f + cell * 0.06f + previewSurfaceOffset.y);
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
                        float colHeight = Mathf.Min(depth * cell * 0.34f, 0.62f);
                        float colOffsetY = -depth * cell * 0.5f + colHeight * 0.5f + 0.08f * cell;
                        box.size = new Vector2((width * cell * 0.70f) / Mathf.Max(0.001f, Mathf.Abs(scale.x)), colHeight / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
                        box.offset = new Vector2(0f, colOffsetY / Mathf.Max(0.001f, Mathf.Abs(scale.y)));
                    }
                }
            }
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
        private void OnDisable() { if (source != null) source.enabled = true; if (visual != null) visual.enabled = false; if (support != null) support.enabled = false; }
        private void OnDestroy()
        {
            if (source != null) source.enabled = true;
            if (visualRoot != null) { if (Application.isPlaying) Destroy(visualRoot); else DestroyImmediate(visualRoot); }
            if (support != null) { if (Application.isPlaying) Destroy(support.gameObject); else DestroyImmediate(support.gameObject); }
        }
    }
}
