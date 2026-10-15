using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    public class Chair : GridObject
    {
        [Header("Chair State")]
        public bool isOccupied = false;
        public Table attachedTable;
        public Transform sitPosition;

        private void Start()
        {
            if (attachedTable == null)
            {
                AutoDetectAdjacentTable();
            }
        }

        public override void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            base.Setup(data, pos, rotation);
            AutoDetectAdjacentTable();
        }

        public Vector3 GetSitPosition()
        {
            return sitPosition != null ? sitPosition.position : transform.position;
        }

        public void SetOccupied(bool occupied)
        {
            isOccupied = occupied;
        }

        /// <summary>
        /// Busca mesas adyacentes en las celdas vecinas (cardinales y diagonales) en la grilla
        /// y se vincula automáticamente si la mesa aún tiene capacidad disponible.
        /// </summary>
        public void AutoDetectAdjacentTable()
        {
            if (GridManager.Instance == null) return;
            if (attachedTable != null && attachedTable.chairs.Contains(this)) return;

            int px = gridPosition.x;
            int py = gridPosition.y;

            // Revisar vecinos inmediatos (cardinales primero, luego diagonales)
            int[] dx = { 0, 0, 1, -1, 1, 1, -1, -1 };
            int[] dy = { 1, -1, 0, 0, 1, -1, 1, -1 };

            for (int i = 0; i < dx.Length; i++)
            {
                var cell = GridManager.Instance.GetCell(px + dx[i], py + dy[i]);
                if (cell != null && cell.occupyingObject is Table table)
                {
                    if (table.RegisterChair(this))
                    {
                        break;
                    }
                }
            }
        }

        protected override void OnDestroy()
        {
            if (attachedTable != null)
            {
                attachedTable.UnregisterChair(this);
            }
            base.OnDestroy();
        }
    }
}

