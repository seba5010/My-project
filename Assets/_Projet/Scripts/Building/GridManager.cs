using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Building
{
    public enum ZoneType
    {
        Kitchen,
        Dining,
        Exterior,
        Farming,
        Market,
        Crafting,
        Terrace,
        FarmingZone = Farming
    }

    public class GridCell
    {
        public int x;
        public int y;
        public bool isWalkable = true;
        public bool isUnlocked = true;
        public bool isStaticObstacle = false;
        public ZoneType zone = ZoneType.Dining;
        public GridObject occupyingObject = null;

        public GridCell(int x, int y, ZoneType zone = ZoneType.Dining, bool isUnlocked = true)
        {
            this.x = x;
            this.y = y;
            this.zone = zone;
            this.isWalkable = true;
            this.isUnlocked = isUnlocked;
        }
    }


    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        [Header("Grid Dimensions")]
        public int gridWidth = 32;
        public int gridHeight = 24;
        public float cellSize = 1f;
        public Vector2 gridOrigin = new Vector2(-16f, -12f);

        [Header("Restaurant Rooms (grid cells, editable data)")]
        [Tooltip("Interior de la cocina. No debe incluir la calle ni el comedor.")]
        public RectInt kitchenBounds = new RectInt(8, 1, 16, 6);
        [Tooltip("Interior del comedor. La separación puede redefinirse sin tocar código.")]
        public RectInt diningBounds = new RectInt(8, 7, 16, 9);
        [Tooltip("Filas de la plaza/paseo comercial.")]
        public RectInt marketBounds = new RectInt(0, 19, 32, 5);

        [Header("Visual Debug")]
        public bool showDebugGrid = false;

        private GridCell[,] cells;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                InitializeGrid();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Los colliders de la escena ya están activos antes de reconstruir los muebles.
        private void Start() => KitchenPartitionGridSync.RegisterStaticPartition(this);

        public void InitializeGrid()
        {
            cells = new GridCell[gridWidth, gridHeight];
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    cells[x, y] = new GridCell(x, y, ResolveDefaultZone(x, y));
                }
            }

            RegisterWallObstacles();
        }

        /// <summary>
        /// Clasificación base de una celda según los límites serializados de cada sala.
        /// La calle y todo lo que queda fuera del comedor/cocina es Exterior, nunca Kitchen.
        /// </summary>
        public ZoneType ResolveDefaultZone(int x, int y)
        {
            if (kitchenBounds.Contains(new Vector2Int(x, y))) return ZoneType.Kitchen;
            if (diningBounds.Contains(new Vector2Int(x, y))) return ZoneType.Dining;
            if (marketBounds.Contains(new Vector2Int(x, y))) return ZoneType.Market;
            return ZoneType.Exterior;
        }

        public bool IsInsideKitchen(int x, int y) => kitchenBounds.Contains(new Vector2Int(x, y));
        public bool IsInsideKitchen(Vector2Int position) => IsInsideKitchen(position.x, position.y);
        public bool IsInsideDining(int x, int y) => diningBounds.Contains(new Vector2Int(x, y));

        /// <summary>
        /// Redefine los límites de cocina/comedor sin tocar código. Se usa para expansiones
        /// y para cualquier herramienta de zonificación que se añada en el futuro.
        /// </summary>
        public void SetRoomBounds(RectInt newKitchenBounds, RectInt newDiningBounds, bool reclassify = true)
        {
            RectInt previousKitchen = kitchenBounds;
            RectInt previousDining = diningBounds;
            kitchenBounds = newKitchenBounds;
            diningBounds = newDiningBounds;
            if (reclassify) ReclassifyRoomCells(previousKitchen, previousDining);
            Debug.Log($"[GridManager] Límites de sala actualizados. Cocina={kitchenBounds}, Comedor={diningBounds}");
        }

        public void ExpandKitchenArea(RectInt expansionBounds)
        {
            UnlockZoneArea(expansionBounds, ZoneType.Kitchen);

            // Si la expansión es hacia el oeste (ej. xMin < kitchenBounds.xMin),
            // abrimos el muro divisor intermedio (x = 7) para que sea 100% transitable
            if (expansionBounds.xMin < kitchenBounds.xMin)
            {
                int dividingX = kitchenBounds.xMin - 1;
                for (int y = expansionBounds.yMin; y < expansionBounds.yMax; y++)
                {
                    UnblockWall(dividingX, y);
                }
                int newOuterWallX = expansionBounds.xMin - 1;
                for (int y = expansionBounds.yMin; y < expansionBounds.yMax; y++)
                {
                    BlockStaticWall(newOuterWallX, y);
                }
            }

            int minX = Mathf.Min(kitchenBounds.xMin, expansionBounds.xMin);
            int maxX = Mathf.Max(kitchenBounds.xMax, expansionBounds.xMax);
            int minY = Mathf.Min(kitchenBounds.yMin, expansionBounds.yMin);
            int maxY = Mathf.Max(kitchenBounds.yMax, expansionBounds.yMax);
            SetRoomBounds(new RectInt(minX, minY, maxX - minX, maxY - minY), diningBounds, true);
            Debug.Log($"[GridManager] ¡Cocina expandida exitosamente a {kitchenBounds}!");
        }

        private void ReclassifyRoomCells(RectInt previousKitchen, RectInt previousDining)
        {
            if (cells == null) return;
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    bool affected = kitchenBounds.Contains(new Vector2Int(x, y))
                        || diningBounds.Contains(new Vector2Int(x, y))
                        || previousKitchen.Contains(new Vector2Int(x, y))
                        || previousDining.Contains(new Vector2Int(x, y));
                    if (!affected) continue;

                    ZoneType current = cells[x, y].zone;
                    if (current != ZoneType.Kitchen && current != ZoneType.Dining) continue;

                    cells[x, y].zone = ResolveDefaultZone(x, y);
                }
            }
        }

        public void RegisterWallObstacles()
        {
            // Muro izquierdo: (7, 1..15)
            for (int y = 1; y <= 15; y++) BlockStaticWall(7, y);

            // Muro derecho: (24, 1..15)
            for (int y = 1; y <= 15; y++) BlockStaticWall(24, y);

            // Muro inferior: (7..24, 0)
            for (int x = 7; x <= 24; x++) BlockStaticWall(x, 0);

            // Muro superior izquierdo: (7..13, 16..17) - cubre la huella fisica de Wall_Top_Left
            for (int x = 7; x <= 13; x++)
            {
                BlockStaticWall(x, 16);
                BlockStaticWall(x, 17);
            }

            // Muro superior derecho: (18..24, 16..17) - cubre la huella fisica de Wall_Top_Right
            for (int x = 18; x <= 24; x++)
            {
                BlockStaticWall(x, 16);
                BlockStaticWall(x, 17);
            }

            // Vano de puerta principal: (14..17, 16..17) siempre transitable
            for (int x = 14; x <= 17; x++)
            {
                if (IsInsideGrid(x, 16))
                {
                    cells[x, 16].isStaticObstacle = false;
                    cells[x, 16].isWalkable = true;
                }
                if (IsInsideGrid(x, 17))
                {
                    cells[x, 17].isStaticObstacle = false;
                    cells[x, 17].isWalkable = true;
                }
            }
        }

        public void UnblockWall(int x, int y)
        {
            if (!IsInsideGrid(x, y)) return;
            cells[x, y].isStaticObstacle = false;
            cells[x, y].isWalkable = true;
        }

        public void UnblockDoorwayCell(int x, int y)
        {
            if (!IsInsideGrid(x, y)) return;
            cells[x, y].isStaticObstacle = false;
            cells[x, y].isWalkable = true;
            cells[x, y].isUnlocked = true;
            if (cells[x, y].zone == ZoneType.Exterior)
            {
                cells[x, y].zone = ZoneType.Dining;
            }
        }

        private void BlockStaticWall(int x, int y)
        {
            if (!IsInsideGrid(x, y)) return;
            cells[x, y].isStaticObstacle = true;
            cells[x, y].isWalkable = false;
        }

        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt((worldPos.x - gridOrigin.x) / cellSize);
            int y = Mathf.FloorToInt((worldPos.y - gridOrigin.y) / cellSize);
            return new Vector2Int(x, y);
        }

        public Vector3 GridToWorld(Vector2Int gridPos, int sizeX = 1, int sizeY = 1)
        {
            float worldX = gridOrigin.x + (gridPos.x + sizeX * 0.5f) * cellSize;
            float worldY = gridOrigin.y + (gridPos.y + sizeY * 0.5f) * cellSize;
            return new Vector3(worldX, worldY, 0f);
        }

        public bool IsInsideGrid(int x, int y)
        {
            return x >= 0 && x < gridWidth && y >= 0 && y < gridHeight;
        }

        public bool IsPlacementInsideGrid(Vector2Int origin, int sizeX, int sizeY)
        {
            if (origin.x < 0 || origin.y < 0) return false;
            if (origin.x + sizeX > gridWidth || origin.y + sizeY > gridHeight) return false;
            return true;
        }

        public bool IsAreaAvailable(int startX, int startY, int sizeX, int sizeY, GridObject ignoreObject = null)
        {
            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (!IsInsideGrid(x, y)) return false;
                    GridCell cell = cells[x, y];
                    if (!cell.isUnlocked || cell.isStaticObstacle) return false;
                    if (cell.occupyingObject != null && cell.occupyingObject != ignoreObject)
                    {
                        return false;
                    }
                    // If cell is marked unwalkable (e.g., static shop/obstacle), disallow placement
                    if (!cell.isWalkable && (cell.occupyingObject == null || cell.occupyingObject != ignoreObject))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public void SetOccupancy(int startX, int startY, int sizeX, int sizeY, GridObject obj, bool blocksWalkability = true)
        {
            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (IsInsideGrid(x, y))
                    {
                        GridCell cell = cells[x, y];
                        // Una casilla pertenece a un único mueble: nunca se encima otro objeto.
                        // Los aparatos de encimera comparten la casilla lógica del mueble anfitrión
                        // mediante SurfaceHost/SocketSurfaceHost, no ocupándola directamente.
                        if (cell.occupyingObject != null && cell.occupyingObject != obj)
                        {
                            // El mesón y su tabla integrada son el mismo mueble: la casilla ya está tomada por él.
                            if (obj != null && cell.occupyingObject.gameObject == obj.gameObject) continue;
                            string rejectedName = obj != null ? obj.name : "null";
                            Debug.LogWarning($"[GridManager] Celda ({x},{y}) ya ocupada por '{cell.occupyingObject.name}'; se ignora '{rejectedName}' para evitar solapamiento.");
                            continue;
                        }
                        cell.occupyingObject = obj;
                        if (!cell.isStaticObstacle)
                            cell.isWalkable = !blocksWalkability;
                    }
                }
            }
        }

        public void ClearOccupancyForObject(int startX, int startY, int sizeX, int sizeY, GridObject expectedObj)
        {
            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (IsInsideGrid(x, y))
                    {
                        // Solo liberar si la celda pertenece a este objeto específico
                        if (expectedObj == null || cells[x, y].occupyingObject == expectedObj)
                        {
                            cells[x, y].occupyingObject = null;
                            cells[x, y].isWalkable = !cells[x, y].isStaticObstacle;
                        }
                    }
                }
            }
        }

        public GridCell GetCell(int x, int y)
        {
            if (IsInsideGrid(x, y)) return cells[x, y];
            return null;
        }

        public bool IsWalkable(int x, int y)
        {
            if (!IsInsideGrid(x, y)) return false;
            return cells[x, y].isWalkable && cells[x, y].isUnlocked;
        }

        /// <summary>
        /// Verifica si una celda es válida, desbloqueada, transitable y (si se exige) interior.
        /// La transitabilidad ya la codifica <see cref="GridCell.isWalkable"/>, por lo que una celda
        /// transitable con objeto no bloqueante (p. ej. puertas) sigue siendo válida para un personaje.
        /// </summary>
        public bool IsCellFreeForCharacter(int x, int y, bool requireInterior = true)
        {
            if (!IsInsideGrid(x, y) || cells == null) return false;
            GridCell cell = cells[x, y];
            if (cell == null || !cell.isUnlocked || cell.isStaticObstacle || !cell.isWalkable) return false;
            if (requireInterior)
            {
                if (cell.zone == ZoneType.Exterior) return false;
                // La franja heredada de mercado (fuera del edificio en 02_Restaurant) no es interior.
                if (cell.zone == ZoneType.Market && marketBounds.Contains(new Vector2Int(x, y))) return false;
            }
            return true;
        }

        /// <summary>
        /// Busca por BFS la celda libre más cercana a <paramref name="origin"/>.
        /// </summary>
        public bool TryFindNearestFreeCell(Vector2Int origin, out Vector2Int freeCell)
        {
            if (cells == null)
            {
                freeCell = origin;
                return false;
            }

            Vector2Int clamped = new Vector2Int(
                Mathf.Clamp(origin.x, 0, Mathf.Max(0, gridWidth - 1)),
                Mathf.Clamp(origin.y, 0, Mathf.Max(0, gridHeight - 1)));

            if (TryFindNearestFreeCellPass(clamped, requireInterior: true, out freeCell))
                return true;

            freeCell = clamped;
            return false;
        }

        private bool TryFindNearestFreeCellPass(Vector2Int origin, bool requireInterior, out Vector2Int freeCell)
        {
            if (IsCellFreeForCharacter(origin.x, origin.y, requireInterior))
            {
                freeCell = origin;
                return true;
            }

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            queue.Enqueue(origin);
            visited.Add(origin);

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            int maxIterations = Mathf.Max(1, gridWidth * gridHeight);
            int iterations = 0;

            while (queue.Count > 0 && iterations++ < maxIterations)
            {
                Vector2Int current = queue.Dequeue();
                for (int i = 0; i < dirs.Length; i++)
                {
                    Vector2Int next = current + dirs[i];
                    if (!IsInsideGrid(next.x, next.y) || visited.Contains(next)) continue;
                    if (IsCellFreeForCharacter(next.x, next.y, requireInterior))
                    {
                        freeCell = next;
                        return true;
                    }
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }

            freeCell = origin;
            return false;
        }

        /// <summary>
        /// Si el actor está sobre un muro, mueble, celda bloqueada o exterior, lo mueve a la celda libre más cercana.
        /// </summary>
        public bool EnsureActorOnFreeCell(Transform actorTransform)
        {
            if (actorTransform == null || cells == null) return false;
            Vector2Int currentCell = WorldToGrid(actorTransform.position);
            if (IsCellFreeForCharacter(currentCell.x, currentCell.y, requireInterior: true))
                return false;

            if (!TryFindNearestFreeCell(currentCell, out Vector2Int freeCell))
                return false;

            Vector3 worldPos = GridToWorld(freeCell);
            actorTransform.position = worldPos;
            Rigidbody2D rb = actorTransform.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = worldPos;
                rb.linearVelocity = Vector2.zero;
            }
            return true;
        }

        public ZoneType GetZoneAt(int x, int y)
        {
            if (!IsInsideGrid(x, y)) return ZoneType.Exterior;
            ZoneType z = cells[x, y].zone;
            return (z == ZoneType.FarmingZone) ? ZoneType.Farming : z;
        }

        public bool IsAreaInAllowedZones(int startX, int startY, int sizeX, int sizeY, List<ZoneType> allowedZones)
        {
            if (allowedZones == null || allowedZones.Count == 0) return true;

            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (!IsInsideGrid(x, y)) return false;
                    ZoneType current = GetZoneAt(x, y);

                    bool isMatch = false;
                    for (int i = 0; i < allowedZones.Count; i++)
                    {
                        ZoneType allowed = allowedZones[i];
                        if (allowed == ZoneType.FarmingZone) allowed = ZoneType.Farming;
                        if (allowed == current)
                        {
                            isMatch = true;
                            break;
                        }
                    }

                    if (!isMatch) return false;
                }
            }
            return true;
        }

        public bool IsAreaUnlocked(int startX, int startY, int sizeX, int sizeY)
        {
            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (!IsInsideGrid(x, y)) return false;
                    if (!cells[x, y].isUnlocked) return false;
                }
            }
            return true;
        }

        public void UnlockZoneArea(RectInt bounds, ZoneType zoneType)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    if (IsInsideGrid(x, y))
                    {
                        cells[x, y].isUnlocked = true;
                        cells[x, y].zone = zoneType;
                    }
                }
            }
            Debug.Log($"[GridManager] Zona {zoneType} desbloqueada en bounds: {bounds}");
        }

        public void LockZoneArea(RectInt bounds, ZoneType zoneType)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    if (IsInsideGrid(x, y))
                    {
                        cells[x, y].isUnlocked = false;
                        cells[x, y].zone = zoneType;
                    }
                }
            }
        }


        private void OnDrawGizmos()
        {
            if (!showDebugGrid) return;

            Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
            for (int x = 0; x <= gridWidth; x++)
            {
                Vector3 from = new Vector3(gridOrigin.x + x * cellSize, gridOrigin.y, 0f);
                Vector3 to = new Vector3(gridOrigin.x + x * cellSize, gridOrigin.y + gridHeight * cellSize, 0f);
                Gizmos.DrawLine(from, to);
            }
            for (int y = 0; y <= gridHeight; y++)
            {
                Vector3 from = new Vector3(gridOrigin.x, gridOrigin.y + y * cellSize, 0f);
                Vector3 to = new Vector3(gridOrigin.x + gridWidth * cellSize, gridOrigin.y + y * cellSize, 0f);
                Gizmos.DrawLine(from, to);
            }
        }
    }
}
