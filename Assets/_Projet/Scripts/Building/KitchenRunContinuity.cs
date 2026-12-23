using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building
{
    // El plano de apoyo es lógico. Solo se dibujan bases para aparatos sin anfitrión.
    public static class KitchenRunContinuity
    {
        public const int RowNorth = 5;
        public const int RowSouth = 1;
        public const int InteriorDoorX = 13;
        /// <summary>
        /// Profundidad en celdas desde el borde trasero (pared) al borde frontal visible de la
        /// cubierta. Los props y aparatos se apoyan en el borde frontal, no contra la pared.
        /// </summary>
        public const float CounterSurfaceInset = 14f / KitchenModuleJoin.PixelsPerCell;

        private sealed class RunSegment
        {
            public float xMin;
            public float xMax;
            public float rowCenterY;
            public float topY;
            public float surfaceY;
            public float halfCell;
        }

        private static readonly List<RunSegment> segments = new List<RunSegment>();
        private static readonly Dictionary<string, GameObject> roots = new Dictionary<string, GameObject>();
        private static Sprite bandSprite;
        private static bool installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Install(true);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "02_Restaurant") Install(true);
            else if (mode == LoadSceneMode.Single) Clear();
        }

        /// <summary>Altura de la encimera compartida, en mundo, de la fila más cercana a la posición dada.</summary>
        public static bool TryGetCounterTop(Vector3 worldPosition, out float topY)
        {
            topY = 0f;
            for (int i = 0; i < segments.Count; i++)
            {
                RunSegment s = segments[i];
                if (worldPosition.x < s.xMin || worldPosition.x >= s.xMax) continue;
                if (Mathf.Abs(worldPosition.y - s.rowCenterY) >= s.halfCell) continue;
                topY = s.topY;
                return true;
            }
            return false;
        }

        /// <summary>True si la posición pertenece a una fila con plano de apoyo lógico.</summary>
        public static bool HasCounterUnder(Vector3 worldPosition)
        {
            return TryGetCounterTop(worldPosition, out _);
        }

        /// <summary>
        /// Plano de apoyo frontal de la cubierta (donde se posan frascos, batidora y aparatos),
        /// 14 píxeles por delante del borde trasero.
        /// </summary>
        public static bool TryGetCounterSurface(Vector3 worldPosition, out float surfaceY)
        {
            surfaceY = 0f;
            for (int i = 0; i < segments.Count; i++)
            {
                RunSegment s = segments[i];
                if (worldPosition.x < s.xMin || worldPosition.x >= s.xMax) continue;
                if (Mathf.Abs(worldPosition.y - s.rowCenterY) >= s.halfCell) continue;
                surfaceY = s.surfaceY;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Reconstruye la franja visual. Idempotente: sin force no hace nada si ya está instalada.
        /// Devuelve true si hay al menos un tramo dibujado.
        /// </summary>
        public static bool Install(bool force = false)
        {
            if (installed && !force) return segments.Count > 0;

            // En partida respeta el estado de guardado; en captura/editor usa posiciones serializadas.
#if UNITY_6000_6_OR_NEWER
            GridObject[] objects = Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude);
#elif UNITY_2023_1_OR_NEWER
            GridObject[] objects = Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            GridObject[] objects = Object.FindObjectsOfType<GridObject>();
#endif
            return InstallForModules(objects);
        }

        public static bool InstallForModules(GridObject[] objects)
        {
            Clear();
            var modulesByRow = new Dictionary<int, List<GridObject>>();
            for (int i = 0; i < objects.Length; i++)
            {
                GridObject obj = objects[i];
                if (obj == null || !obj.gameObject.activeInHierarchy || obj.IsBeingDestroyed || obj.furnitureData == null) continue;
                if (!KitchenModuleRules.IsKitchen(obj.furnitureData) || obj.SurfaceHost != null ||
                    obj.SocketSurfaceHost != null || KitchenModuleRules.IsDoor(obj.furnitureData)) continue;
                int row = obj.gridPosition.y;

                if (!modulesByRow.TryGetValue(row, out List<GridObject> list))
                {
                    list = new List<GridObject>();
                    modulesByRow[row] = list;
                }
                list.Add(obj);
            }

            KitchenModuleJoin.PresentColumns(modulesByRow.Values);
            int minX = 8, maxX = 23;
            if (GridManager.Instance != null)
            {
                RectInt kitchen = GridManager.Instance.kitchenBounds;
                minX = kitchen.xMin;
                maxX = kitchen.xMax - 1;
            }

            foreach (KeyValuePair<int, List<GridObject>> pair in modulesByRow)
            {
                BuildRow(pair.Key, pair.Value, minX, maxX);
            }

            foreach (var row in modulesByRow.Values)
                foreach (var module in row)
                    if (KitchenModuleRules.IsCounterAppliance(module.furnitureData) &&
                        module.TryGetComponent<KitchenFurniturePresentation>(out var presentation))
                        presentation.Refresh();
            installed = true;
            return segments.Count > 0;
        }

        /// <summary>Descarta las bases de aparatos y sus planos de apoyo.</summary>
        public static void Clear()
        {
            foreach (KeyValuePair<string, GameObject> pair in roots)
            {
                if (pair.Value == null) continue;
                pair.Value.SetActive(false);
                if (Application.isPlaying) Object.Destroy(pair.Value);
                else Object.DestroyImmediate(pair.Value);
            }
            roots.Clear();
            segments.Clear();
            installed = false;
        }

        /// <summary>
        /// Tramos de celdas (xMin..xMax inclusivo) que cubre la franja de una pared.
        /// Excluye la puerta interior y nunca devuelve celdas fuera del rango de la cocina.
        /// </summary>
        public static List<Vector2Int> ComputeSegments(int minX, int maxX, int doorX)
        {
            var result = new List<Vector2Int>();
            if (maxX < minX) return result;

            if (doorX >= minX && doorX <= maxX)
            {
                if (doorX - 1 >= minX) result.Add(new Vector2Int(minX, doorX - 1));
                if (doorX + 1 <= maxX) result.Add(new Vector2Int(doorX + 1, maxX));
            }
            else
            {
                result.Add(new Vector2Int(minX, maxX));
            }
            return result;
        }

        private static void BuildRow(int row, List<GridObject> modules, int minX, int maxX)
        {
            if (modules == null || modules.Count == 0) return;
            var cells = KitchenModuleJoin.Coverage(modules);
            var dish = row == RowSouth ? GameObject.Find("Prop_DishCounterBase") : null;
            var rack = new Vector2Int(19, RowSouth);
            if (dish != null && dish.scene == modules[0].gameObject.scene)
                cells.Add(rack);
            else dish = null;
            KitchenModuleJoin.PresentRow(modules, cells);
            if (row != RowSouth && row != RowNorth) return;

            float cell = GridManager.Instance != null ? GridManager.Instance.cellSize : 1f;
            if (cell <= 0.0001f) cell = 1f;

            GridObject reference = modules[0];
            Vector2Int dims = new Vector2Int(reference.CurrentSizeX, reference.CurrentSizeY);
            float originX = reference.transform.position.x - (reference.gridPosition.x + dims.x * 0.5f) * cell;
            float originY = reference.transform.position.y - (reference.gridPosition.y + dims.y * 0.5f) * cell;

            float baseY = originY + row * cell;
            float topY = baseY + SupportHeight * cell;

            string rootName = row == RowNorth ? "KitchenRunVisual_North" : "KitchenRunVisual_South";
            GameObject root = new GameObject(rootName);
            root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(null, false);
            roots[rootName] = root;

            ResolveBandSorting(modules, out int layer, out int order);
            Sprite sprite = ResolveBandSprite();
            if (sprite == null) return;

            List<Vector2Int> ranges = ComputeSegments(minX, maxX, row == RowNorth ? InteriorDoorX : int.MinValue);
            for (int r = 0; r < ranges.Count; r++)
            {
                float segMinWorld = originX + ranges[r].x * cell;
                float segMaxWorld = originX + (ranges[r].y + 1) * cell;
                segments.Add(new RunSegment
                {
                    xMin = segMinWorld,
                    xMax = segMaxWorld,
                    rowCenterY = originY + (row + 0.5f) * cell,
                    halfCell = cell * 0.5f,
                    topY = topY,
                    surfaceY = topY - CounterSurfaceInset * cell
                });
            }

            if (dish != null && dish.TryGetComponent<SpriteRenderer>(out var cabinet))
            {
                var variant = KitchenModuleJoin.Resolve("kitchen_dish_rack", KitchenModuleJoin.At(cells, rack, 1), null);
                if (variant != null) cabinet.sprite = variant;
            }
            foreach (var module in modules)
            {
                if (module.rotationDegrees != 0 || !KitchenModuleJoin.NeedsBase(module.furnitureData.furnitureID)) continue;
                var pos = module.gridPosition;
                if (pos.x < minX || pos.x > maxX || (row == RowNorth && pos.x == InteriorDoorX)) continue;
                var chunk = new GameObject(rootName + "_" + pos.x);
                chunk.hideFlags = HideFlags.DontSave;
                chunk.transform.SetParent(root.transform, false);
                var sr = chunk.AddComponent<SpriteRenderer>();
                sr.sortingLayerID = layer;
                sr.sortingOrder = order;
                sr.sprite = KitchenModuleJoin.Resolve("kitchen_worktop", KitchenModuleJoin.At(cells, pos, 1), sprite);
                float center = originX + (pos.x + 0.5f) * cell;
                float bottom = baseY + KitchenModuleJoin.Foot * cell;
                if (sr.sprite != sprite) KitchenModuleJoin.Fit(sr, cell, cell, bottom, center);
                else FitToBand(sr, cell, (KitchenModuleRules.CounterTopHeight - KitchenModuleJoin.Foot) * cell, bottom, center);
            }
        }

        // Borde posterior de la cubierta a 44 píxeles de la base.
        public const float SupportHeight = KitchenModuleJoin.Foot + 44f / KitchenModuleJoin.PixelsPerCell;

        private static void FitToBand(SpriteRenderer renderer, float width, float height, float bottomY, float centerX)
        {
            Sprite sprite = renderer.sprite;
            // The front worktop has transparent padding. Fit the painted area to the run.
            Rect ink = sprite.name == "station_prep_table_steel"
                ? new Rect(2, 0, 45, 25) : new Rect(Vector2.zero, sprite.rect.size);
            float dx = width / ink.width;
            float dy = height / ink.height;
            renderer.transform.localScale = new Vector3(dx * sprite.pixelsPerUnit, dy * sprite.pixelsPerUnit, 1);
            renderer.transform.localPosition = new Vector3(centerX + (sprite.pivot.x - ink.center.x) * dx,
                bottomY + (sprite.pivot.y - ink.yMin) * dy, 0);
        }

        private static void ResolveBandSorting(List<GridObject> modules, out int layer, out int order)
        {
            layer = 0;
            int lowestLayer = SortingLayer.GetLayerValueFromID(layer);
            order = -1;
            foreach (var module in modules)
            {
                foreach (var sr in module.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    int value = SortingLayer.GetLayerValueFromID(sr.sortingLayerID);
                    if (value > lowestLayer || (value == lowestLayer && sr.sortingOrder > order)) continue;
                    lowestLayer = value;
                    layer = sr.sortingLayerID;
                    order = sr.sortingOrder - 1;
                }
            }
        }

        private static Sprite ResolveBandSprite()
        {
            if (bandSprite != null) return bandSprite;

            FurnitureSO worktop = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
            if (worktop != null) bandSprite = worktop.spriteFront;
            if (bandSprite == null)
            {
                FurnitureSO cabinet = Resources.Load<FurnitureSO>("Furniture/kitchen_drawer_cabinet");
                if (cabinet != null) bandSprite = cabinet.spriteFront;
            }
            return bandSprite;
        }
    }
}
