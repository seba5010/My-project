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
        /// Orienta la silla de forma automática hacia la mesa asociada.
        /// Si la mesa está arriba de la silla, la silla mira al norte (180° / espalda).
        /// Si la mesa está abajo de la silla, la silla mira al sur (0° / frente).
        /// Si la mesa está a la derecha, la silla mira al este (90° / perfil derecho).
        /// Si la mesa está a la izquierda, la silla mira al oeste (270° / perfil izquierdo).
        /// </summary>
        public void UpdateChairFacing(Table table)
        {
            if (table == null) return;

            float tableCenterX = table.gridPosition.x + (table.CurrentSizeX - 1) * 0.5f;
            float tableCenterY = table.gridPosition.y + (table.CurrentSizeY - 1) * 0.5f;

            float diffX = tableCenterX - gridPosition.x;
            float diffY = tableCenterY - gridPosition.y;

            int targetRotation = 0;
            if (Mathf.Abs(diffY) >= Mathf.Abs(diffX))
            {
                targetRotation = (diffY > 0) ? 180 : 0;
            }
            else
            {
                targetRotation = (diffX > 0) ? 90 : 270;
            }

            ApplyRotationVisuals(targetRotation);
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
            IsBeingDestroyed = true;
            if (attachedTable != null)
            {
                attachedTable.UnregisterChair(this, reparent: false);
            }
            base.OnDestroy();
        }
    }
}

