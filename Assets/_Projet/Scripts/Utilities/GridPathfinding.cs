using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;

namespace VillaDelChef.Utilities
{
    public class PathNode
    {
        public int x;
        public int y;
        public int gCost;
        public int hCost;
        public int fCost => gCost + hCost;
        public PathNode parent;

        public PathNode(int x, int y)
        {
            this.x = x;
            this.y = y;
        }
    }

    public static class GridPathfinding
    {
        /// <summary>
        /// Busca ruta hacia un GridObject considerando su huella y orientación completas.
        /// </summary>
        public static List<Vector2Int> FindPath(Vector2Int start, GridObject targetObject)
        {
            if (targetObject == null) return null;
            return FindPath(start, targetObject.gridPosition, targetObject.CurrentSizeX, targetObject.CurrentSizeY);
        }

        /// <summary>
        /// Busca ruta hacia una posición o huella multicelda.
        /// Retorna null si no hay ruta posible (o está completamente bloqueado).
        /// Retorna lista vacía si ya se encuentra en el destino o en uno de los puntos transitables del perímetro.
        /// Retorna lista con pasos si se requiere desplazamiento.
        /// </summary>
        public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int end, int targetSizeX = 1, int targetSizeY = 1)
        {
            return FindPath(start, end, targetSizeX, targetSizeY, null);
        }

        public static List<Vector2Int> FindPath(
            Vector2Int start,
            Vector2Int end,
            int targetSizeX,
            int targetSizeY,
            System.Func<int, int, bool> cellFilter)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) return null;

            if (!grid.IsInsideGrid(start.x, start.y) || !grid.IsInsideGrid(end.x, end.y))
            {
                return null;
            }

            // Si start == end y el destino es transitable (ej. casilla vacía 1x1)
            if (start == end && targetSizeX == 1 && targetSizeY == 1 && grid.IsWalkable(end.x, end.y) &&
                (cellFilter == null || cellFilter(end.x, end.y)))
            {
                return new List<Vector2Int>();
            }

            // Resolver huella de GridObject si la celda objetivo tiene uno asignado
            GridCell targetCell = grid.GetCell(end.x, end.y);
            if (targetCell != null && !targetCell.isUnlocked)
            {
                return null;
            }
            if (targetCell != null && targetCell.occupyingObject != null)
            {
                GridObject obj = targetCell.occupyingObject;
                end = obj.gridPosition;
                targetSizeX = obj.CurrentSizeX;
                targetSizeY = obj.CurrentSizeY;
            }

            HashSet<Vector2Int> goals = new HashSet<Vector2Int>();

            // Si es celda 1x1 y es transitable directamente
            if (targetSizeX == 1 && targetSizeY == 1 && grid.IsWalkable(end.x, end.y) &&
                (cellFilter == null || cellFilter(end.x, end.y)))
            {
                goals.Add(end);
            }
            else
            {
                // Objeto o casilla bloqueada: obtener todos los puntos transitables del perímetro completo (R11)
                List<Vector2Int> walkableNeighbors;
                if (targetCell != null && targetCell.occupyingObject != null)
                {
                    walkableNeighbors = GetPerimeterWalkableNeighbors(end.x, end.y, targetSizeX, targetSizeY, grid, cellFilter);
                }
                else if (targetSizeX > 1 || targetSizeY > 1)
                {
                    walkableNeighbors = GetPerimeterWalkableNeighbors(end.x, end.y, targetSizeX, targetSizeY, grid, cellFilter);
                }
                else
                {
                    // Si no hay GridObject pero hay celdas contiguas no transitables, inspeccionar perímetro del cluster
                    walkableNeighbors = GetContiguousUnwalkablePerimeter(end, grid, cellFilter);
                }

                if (walkableNeighbors.Count == 0)
                {
                    return null; // Objetivo completamente encerrado
                }

                foreach (var n in walkableNeighbors)
                {
                    goals.Add(n);
                }
            }

            // Si la posición inicial ya es uno de los puntos de interacción válidos
            if (goals.Contains(start))
            {
                return new List<Vector2Int>();
            }

            List<PathNode> openList = new List<PathNode>();
            HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, PathNode> allNodes = new Dictionary<Vector2Int, PathNode>();

            PathNode startNode = new PathNode(start.x, start.y) { gCost = 0, hCost = CalculateDistanceToAnyGoal(start, goals) };
            openList.Add(startNode);
            allNodes[start] = startNode;

            var neighbors = new List<Vector2Int>(4);
            int iterations = 0;
            const int maxIterations = 1000;

            while (openList.Count > 0 && iterations++ < maxIterations)
            {
                PathNode current = openList[0];
                for (int i = 1; i < openList.Count; i++)
                {
                    if (openList[i].fCost < current.fCost || (openList[i].fCost == current.fCost && openList[i].hCost < current.hCost))
                    {
                        current = openList[i];
                    }
                }

                if (goals.Contains(new Vector2Int(current.x, current.y)))
                {
                    return RetracePath(startNode, current);
                }

                openList.Remove(current);
                closedSet.Add(new Vector2Int(current.x, current.y));

                FillNeighbors(current.x, current.y, grid, neighbors, cellFilter);
                foreach (Vector2Int neighborPos in neighbors)
                {
                    if (closedSet.Contains(neighborPos)) continue;

                    int tentativeGCost = current.gCost + 10;
                    // Un nodo conocido que no esta cerrado sigue en openList.
                    bool discovered = allNodes.TryGetValue(neighborPos, out PathNode neighbor);
                    if (!discovered)
                    {
                        neighbor = new PathNode(neighborPos.x, neighborPos.y);
                        allNodes[neighborPos] = neighbor;
                    }

                    if (tentativeGCost < neighbor.gCost || !discovered)
                    {
                        neighbor.gCost = tentativeGCost;
                        neighbor.hCost = CalculateDistanceToAnyGoal(neighborPos, goals);
                        neighbor.parent = current;

                        if (!discovered)
                        {
                            openList.Add(neighbor);
                        }
                    }
                }
            }

            return null; // Ruta no encontrada
        }

        // El orden cardinal determina el desempate de A*.
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };

        private static void FillNeighbors(int x, int y, GridManager grid, List<Vector2Int> neighbors, System.Func<int, int, bool> cellFilter = null)
        {
            neighbors.Clear();
            foreach (var dir in Directions)
            {
                int nx = x + dir.x;
                int ny = y + dir.y;
                if (grid.IsInsideGrid(nx, ny) && grid.IsWalkable(nx, ny) && (cellFilter == null || cellFilter(nx, ny)))
                {
                    neighbors.Add(new Vector2Int(nx, ny));
                }
            }
        }

        /// <summary>
        /// Retorna todos los vecinos transitables del perímetro de una celda o de su objeto ocupante.
        /// </summary>
        public static List<Vector2Int> GetAllWalkableNeighbors(Vector2Int pos, GridManager grid)
        {
            if (grid == null) return new List<Vector2Int>();
            GridCell cell = grid.GetCell(pos.x, pos.y);
            if (cell != null && cell.occupyingObject != null)
            {
                GridObject obj = cell.occupyingObject;
                return GetPerimeterWalkableNeighbors(obj.gridPosition.x, obj.gridPosition.y, obj.CurrentSizeX, obj.CurrentSizeY, grid);
            }
            return GetContiguousUnwalkablePerimeter(pos, grid);
        }

        /// <summary>
        /// Retorna todos los vecinos transitables del perímetro de una huella multicelda (R11).
        /// </summary>
        public static List<Vector2Int> GetAllWalkableNeighbors(int startX, int startY, int sizeX, int sizeY, GridManager grid)
        {
            return GetPerimeterWalkableNeighbors(startX, startY, sizeX, sizeY, grid);
        }

        public static List<Vector2Int> GetPerimeterWalkableNeighbors(int startX, int startY, int sizeX, int sizeY, GridManager grid, System.Func<int, int, bool> cellFilter = null)
        {
            List<Vector2Int> result = new List<Vector2Int>();
            if (grid == null) return result;

            HashSet<Vector2Int> added = new HashSet<Vector2Int>();

            // Perímetro inferior (y = startY - 1) y superior (y = startY + sizeY)
            for (int x = startX; x < startX + sizeX; x++)
            {
                CheckAndAddPerimeterCell(x, startY - 1, grid, result, added, cellFilter);
                CheckAndAddPerimeterCell(x, startY + sizeY, grid, result, added, cellFilter);
            }

            // Perímetro izquierdo (x = startX - 1) y derecho (x = startX + sizeX)
            for (int y = startY; y < startY + sizeY; y++)
            {
                CheckAndAddPerimeterCell(startX - 1, y, grid, result, added, cellFilter);
                CheckAndAddPerimeterCell(startX + sizeX, y, grid, result, added, cellFilter);
            }

            return result;
        }

        private static void CheckAndAddPerimeterCell(int x, int y, GridManager grid, List<Vector2Int> result, HashSet<Vector2Int> added, System.Func<int, int, bool> cellFilter = null)
        {
            Vector2Int pos = new Vector2Int(x, y);
            if (!added.Contains(pos) && grid.IsInsideGrid(x, y) && grid.IsWalkable(x, y) && (cellFilter == null || cellFilter(x, y)))
            {
                added.Add(pos);
                result.Add(pos);
            }
        }

        private static List<Vector2Int> GetContiguousUnwalkablePerimeter(Vector2Int origin, GridManager grid, System.Func<int, int, bool> cellFilter = null)
        {
            List<Vector2Int> result = new List<Vector2Int>();
            if (grid == null) return result;

            // Si la celda de origen es transitable, sus vecinos son los 4 adyacentes
            if (grid.IsWalkable(origin.x, origin.y))
            {
                FillNeighbors(origin.x, origin.y, grid, result, cellFilter);
                return result;
            }

            HashSet<Vector2Int> unwalkableCluster = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(origin);
            unwalkableCluster.Add(origin);

            const int maxClusterSize = 36;
            while (queue.Count > 0 && unwalkableCluster.Count < maxClusterSize)
            {
                Vector2Int curr = queue.Dequeue();
                foreach (var dir in Directions)
                {
                    Vector2Int next = curr + dir;
                    if (grid.IsInsideGrid(next.x, next.y) && !grid.IsWalkable(next.x, next.y) && !unwalkableCluster.Contains(next))
                    {
                        GridCell nextCell = grid.GetCell(next.x, next.y);
                        if (nextCell != null && nextCell.occupyingObject == null)
                        {
                            unwalkableCluster.Add(next);
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            HashSet<Vector2Int> added = new HashSet<Vector2Int>();
            foreach (var cell in unwalkableCluster)
            {
                foreach (var dir in Directions)
                {
                    Vector2Int p = cell + dir;
                    if (!unwalkableCluster.Contains(p) && !added.Contains(p) && grid.IsInsideGrid(p.x, p.y) && grid.IsWalkable(p.x, p.y) && (cellFilter == null || cellFilter(p.x, p.y)))
                    {
                        added.Add(p);
                        result.Add(p);
                    }
                }
            }

            return result;
        }

        private static int CalculateDistanceToAnyGoal(Vector2Int a, HashSet<Vector2Int> goals)
        {
            int minDst = int.MaxValue;
            foreach (var g in goals)
            {
                int dst = (Mathf.Abs(a.x - g.x) + Mathf.Abs(a.y - g.y)) * 10;
                if (dst < minDst) minDst = dst;
            }
            return minDst;
        }

        private static int CalculateDistance(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            return (dx + dy) * 10;
        }

        private static List<Vector2Int> RetracePath(PathNode start, PathNode end)
        {
            List<Vector2Int> path = new List<Vector2Int>();
            PathNode curr = end;
            int maxSteps = 1000;
            while (curr != null && (curr.x != start.x || curr.y != start.y) && --maxSteps > 0)
            {
                path.Add(new Vector2Int(curr.x, curr.y));
                curr = curr.parent;
            }
            path.Reverse();
            return path;
        }
    }
}
