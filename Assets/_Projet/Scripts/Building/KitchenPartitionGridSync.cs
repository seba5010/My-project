using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building
{
    /// <summary>
    /// Complemento opcional de la puerta interior. Sincroniza las celdas bloqueadas
    /// con los colliders reales de las paredes Kitchen_Partition, no con un rectangulo
    /// fijo e inmutable. No modifica guardados ni mueve muebles.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KitchenPartitionGridSync : MonoBehaviour
    {
        [Min(0.1f)] public float refreshInterval = 0.5f;
        private readonly HashSet<Vector2Int> ownedCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> nextCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> previousOwnedScratch = new HashSet<Vector2Int>();
        private readonly List<BoxCollider2D> wallColliders = new List<BoxCollider2D>();
        private float nextRefresh;
        private GridManager grid;
        private bool dirty = true;

        private void OnEnable()
        {
            GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked;
            GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
        }

        private void OnDisable()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
        }

        private void Start()
        {
            grid = GridManager.Instance;
            RefreshWallCache();
            if (grid != null)
            {
                Synchronize();
                dirty = false;
            }
            else
            {
                dirty = true;
                nextRefresh = 0f;
            }
        }

        private void Update()
        {
            if (!dirty) return;
            if (grid == null)
            {
                if (Time.unscaledTime < nextRefresh) return;
                nextRefresh = Time.unscaledTime + refreshInterval;
                grid = GridManager.Instance;
                if (grid == null) return;
            }

            RefreshWallCache();
            Synchronize();
            dirty = false;
        }

        private void HandleExpansionUnlocked(ExpansionSO _)
        {
            MarkDirty();
        }

        private void HandleBuildModeToggled(bool _)
        {
            MarkDirty();
        }

        public void ForceRefresh()
        {
            grid = GridManager.Instance;
            RefreshWallCache();
            if (grid != null)
            {
                Synchronize();
                dirty = false;
            }
            else
            {
                dirty = true;
                nextRefresh = 0f;
            }
        }

        private void MarkDirty()
        {
            dirty = true;
        }

        // La escena base tiene los muros físicos pero no siempre el componente
        // opcional de puertas móviles. En ese caso basta una lectura al crear la grilla.
        internal static void RegisterStaticPartition(GridManager grid)
        {
            foreach (var sync in FindObjectsByType<KitchenPartitionGridSync>())
                if (sync.isActiveAndEnabled && sync.gameObject.scene == grid.gameObject.scene) return;

            var cells = new HashSet<Vector2Int>();
            CollectWallCells(grid, cells);
            foreach (var pos in cells)
            {
                var cell = grid.GetCell(pos.x, pos.y);
                cell.isStaticObstacle = true;
                cell.isWalkable = false;
            }
        }

        private static bool IsPartitionWall(BoxCollider2D wall, GridManager grid)
        {
            return wall != null && wall.enabled && wall.gameObject.scene == grid.gameObject.scene &&
                   !wall.isTrigger && wall.name.StartsWith("Wall_Kitchen_Partition_", System.StringComparison.Ordinal);
        }

        private void RefreshWallCache()
        {
            wallColliders.Clear();
            if (grid == null) return;
            BoxCollider2D[] allColliders = FindObjectsByType<BoxCollider2D>();
            for (int i = 0; i < allColliders.Length; i++)
            {
                BoxCollider2D wall = allColliders[i];
                if (IsPartitionWall(wall, grid)) wallColliders.Add(wall);
            }
        }

        private static void CollectWallCells(GridManager grid, HashSet<Vector2Int> nextCells)
        {
            // Se escanean solo paredes de separacion. La puerta es un trigger
            // transitable, y el pase al comedor queda sujeto a su GridObject.
            BoxCollider2D[] allColliders = FindObjectsByType<BoxCollider2D>();
            nextCells.Clear();
            foreach (var wall in allColliders)
            {
                if (!IsPartitionWall(wall, grid)) continue;
                Bounds bounds = wall.bounds;
                Vector2Int min = grid.WorldToGrid(bounds.min);
                Vector2Int max = grid.WorldToGrid(bounds.max);
                for (int x = Mathf.Max(0, min.x); x <= Mathf.Min(grid.gridWidth - 1, max.x); x++)
                for (int y = Mathf.Max(0, min.y); y <= Mathf.Min(grid.gridHeight - 1, max.y); y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (wall.OverlapPoint(grid.GridToWorld(cell))) nextCells.Add(cell);
                }
            }
        }

        private void CollectWallCellsFromCache(HashSet<Vector2Int> targetCells)
        {
            targetCells.Clear();
            for (int i = 0; i < wallColliders.Count; i++)
            {
                BoxCollider2D wall = wallColliders[i];
                if (!IsPartitionWall(wall, grid)) continue;
                Bounds bounds = wall.bounds;
                Vector2Int min = grid.WorldToGrid(bounds.min);
                Vector2Int max = grid.WorldToGrid(bounds.max);
                for (int x = Mathf.Max(0, min.x); x <= Mathf.Min(grid.gridWidth - 1, max.x); x++)
                for (int y = Mathf.Max(0, min.y); y <= Mathf.Min(grid.gridHeight - 1, max.y); y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (wall.OverlapPoint(grid.GridToWorld(cell))) targetCells.Add(cell);
                }
            }
        }

        private void Synchronize()
        {
            CollectWallCellsFromCache(nextCells);
            // Conservar la propiedad de las celdas ya sincronizadas de una iteracion a otra.
            // Sin esta copia, una celda marcada previamente pareceria pertenecer a otro muro.
            previousOwnedScratch.Clear();
            previousOwnedScratch.UnionWith(ownedCells);
            foreach (var previouslyOwned in previousOwnedScratch)
            {
                if (nextCells.Contains(previouslyOwned)) continue;
                GridCell cell = grid.GetCell(previouslyOwned.x, previouslyOwned.y);
                if (cell == null) continue;
                cell.isStaticObstacle = false;
                cell.isWalkable = cell.occupyingObject == null;
            }
            ownedCells.Clear();
            foreach (var cellPos in nextCells)
            {
                GridCell cell = grid.GetCell(cellPos.x, cellPos.y);
                if (cell == null) continue;
                // No reclamamos obstaculos estaticos ajenos, por ejemplo muro exterior.
                if (!cell.isStaticObstacle || previousOwnedScratch.Contains(cellPos))
                {
                    cell.isStaticObstacle = true;
                    cell.isWalkable = false;
                    ownedCells.Add(cellPos);
                }
            }
        }

        // No se obliga a limpiar en OnDisable: el grid se reconstruye al cargar
        // una escena, y una puerta desactivada no debe desactivar muros existentes.
    }
}
