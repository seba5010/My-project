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
        public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int end)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) return null;

            if (!grid.IsInsideGrid(start.x, start.y) || !grid.IsInsideGrid(end.x, end.y))
            {
                return null;
            }

            // F16: Si start == end, ya se encuentra en el destino (ruta vacía válida con éxito)
            if (start == end)
            {
                return new List<Vector2Int>();
            }

            // F17: Evaluar TODOS los vecinos transitables del destino si está bloqueado, no solo el primero
            HashSet<Vector2Int> goals = new HashSet<Vector2Int>();
            if (grid.IsWalkable(end.x, end.y))
            {
                goals.Add(end);
            }
            else
            {
                List<Vector2Int> walkableNeighbors = GetAllWalkableNeighbors(end, grid);
                if (walkableNeighbors.Count == 0)
                {
                    return null;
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

            int iterations = 0;
            const int maxIterations = 800; // Mobile safety guard against infinite loops

            while (openList.Count > 0 && iterations++ < maxIterations)
            {
                // Get node with lowest fCost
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

                foreach (Vector2Int neighborPos in GetNeighbors(current.x, current.y, grid))
                {
                    if (closedSet.Contains(neighborPos)) continue;

                    int tentativeGCost = current.gCost + 10;
                    PathNode neighbor;
                    if (!allNodes.TryGetValue(neighborPos, out neighbor))
                    {
                        neighbor = new PathNode(neighborPos.x, neighborPos.y);
                        allNodes[neighborPos] = neighbor;
                    }

                    if (tentativeGCost < neighbor.gCost || !openList.Contains(neighbor))
                    {
                        neighbor.gCost = tentativeGCost;
                        neighbor.hCost = CalculateDistanceToAnyGoal(neighborPos, goals);
                        neighbor.parent = current;

                        if (!openList.Contains(neighbor))
                        {
                            openList.Add(neighbor);
                        }
                    }
                }
            }

            return null; // Path not found
        }

        private static List<Vector2Int> GetNeighbors(int x, int y, GridManager grid)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>();
            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(0, -1),
                new Vector2Int(-1, 0)
            };

            foreach (var dir in directions)
            {
                int nx = x + dir.x;
                int ny = y + dir.y;
                if (grid.IsInsideGrid(nx, ny) && grid.IsWalkable(nx, ny))
                {
                    neighbors.Add(new Vector2Int(nx, ny));
                }
            }
            return neighbors;
        }

        public static List<Vector2Int> GetAllWalkableNeighbors(Vector2Int pos, GridManager grid)
        {
            List<Vector2Int> list = new List<Vector2Int>();
            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(0, -1),
                new Vector2Int(-1, 0)
            };

            foreach (var dir in directions)
            {
                int nx = pos.x + dir.x;
                int ny = pos.y + dir.y;
                if (grid.IsInsideGrid(nx, ny) && grid.IsWalkable(nx, ny))
                {
                    list.Add(new Vector2Int(nx, ny));
                }
            }
            return list;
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
