using System.Collections.Generic;
using UnityEngine;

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
        private float nextRefresh;
        private GridManager grid;

        private void Start()
        {
            grid = GridManager.Instance;
            if (grid != null) Synchronize();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + refreshInterval;
            grid = GridManager.Instance;
            if (grid != null) Synchronize();
        }

        private void Synchronize()
        {
            // Se escanean solo paredes de separacion. La puerta es un trigger
            // transitable, y el pase al comedor queda sujeto a su GridObject.
            BoxCollider2D[] allColliders = FindObjectsByType<BoxCollider2D>();
            var walls = new List<BoxCollider2D>();
            foreach (var collider in allColliders)
                if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy &&
                    !collider.isTrigger && collider.name.StartsWith("Wall_Kitchen_Partition_", System.StringComparison.Ordinal))
                    walls.Add(collider);

            nextCells.Clear();
            foreach (var wall in walls)
            {
                Bounds bounds = wall.bounds;
                Vector2Int min = grid.WorldToGrid(bounds.min);
                Vector2Int max = grid.WorldToGrid(bounds.max);
                for (int x = Mathf.Max(0, min.x); x <= Mathf.Min(grid.gridWidth - 1, max.x); x++)
                for (int y = Mathf.Max(0, min.y); y <= Mathf.Min(grid.gridHeight - 1, max.y); y++)
                {
                    var p = new Vector2(grid.GridToWorld(new Vector2Int(x, y)).x,
                                        grid.GridToWorld(new Vector2Int(x, y)).y);
                    if (wall.OverlapPoint(p)) nextCells.Add(new Vector2Int(x, y));
                }
            }

            // Conservar la propiedad de las celdas ya sincronizadas de una iteracion a otra.
            // Sin esta copia, una celda marcada previamente pareceria pertenecer a otro muro.
            var previousOwned = new HashSet<Vector2Int>(ownedCells);
            foreach (var previouslyOwned in previousOwned)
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
                if (!cell.isStaticObstacle || previousOwned.Contains(cellPos))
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
