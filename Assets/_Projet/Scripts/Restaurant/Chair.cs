using System.Collections.Generic;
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
            EnsureNonBlockingColliders();
            if (attachedTable == null)
            {
                AutoDetectAdjacentTable();
            }
            else
            {
                UpdateChairFacing(attachedTable);
            }

            EnsureDefaultFacingWhenUnlinked();
        }

        public override void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            base.Setup(data, pos, rotation);
            EnsureNonBlockingColliders();
            AutoDetectAdjacentTable();
            EnsureDefaultFacingWhenUnlinked();
        }

        /// <summary>
        /// Rotar una silla ya colocada nunca debe dejarla de espaldas a su mesa:
        /// si está vinculada se re-orienta hacia ella; si está libre se reevalúa su entorno.
        /// </summary>
        public override void Rotate()
        {
            if (isOccupied || (attachedTable != null && attachedTable.BlocksBuilding)) return;
            if (!TryRotate()) return;
            if (attachedTable != null) UpdateChairFacing(attachedTable);
            else AutoDetectAdjacentTable();
        }

        /// <summary>
        /// Las sillas son mobiliario bajo: cualquier collider heredado de la
        /// construcción (BuildManager) se vuelve trigger para que nunca bloqueen
        /// el paso del jugador ni de los comensales alrededor de las mesas.
        /// </summary>
        public void EnsureNonBlockingColliders()
        {
            Collider2D[] colliders = GetComponents<Collider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D collider = colliders[i];
                if (collider != null && !collider.isTrigger)
                {
                    collider.isTrigger = true;
                }
            }
        }

        public Vector3 GetSitPosition()
        {
            // Un ancla puesta a mano manda; la de fábrica está en el centro de la silla.
            if (sitPosition != null && sitPosition.localPosition != Vector3.zero) return sitPosition.position;
            return furnitureData != null ? transform.position + SitOffset(rotationDegrees) : transform.position;
        }

        /// <summary>
        /// Baja al comensal para que apoye la cadera en el asiento y los pies cerca del suelo.
        /// Medido con las hojas Sit de amaro, conny, millaray y mario sobre chair_wood; antes los
        /// pies quedaban encima del asiento.
        /// </summary>
        public static Vector3 SitOffset(int rotation)
        {
            switch (((rotation % 360) + 360) % 360)
            {
                case 0: return new Vector3(0f, -0.28f, 0f);
                case 90: return new Vector3(0.03f, -0.38f, 0f);
                case 180: return new Vector3(0f, -0.12f, 0f);
                default: return new Vector3(-0.03f, -0.38f, 0f);
            }
        }

        /// <summary>
        /// Capas alrededor de la mesa: silla norte, comensal norte (mesa - 1), mesa, comensal sur
        /// (mesa + 4) y silla sur con su respaldo delante. Los muebles creados por código nacen
        /// todos en la misma capa y la silla norte tapaba al cliente.
        /// </summary>
        private void ApplyTableDepth(Table table)
        {
            var own = GetComponentInChildren<SpriteRenderer>();
            var surface = table.GetComponent<SpriteRenderer>();
            if (own == null || surface == null) return;
            own.sortingLayerID = surface.sortingLayerID;
            own.sortingOrder = surface.sortingOrder + (rotationDegrees == 0 ? -2 : rotationDegrees == 180 ? 5 : 0);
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
            ApplyTableDepth(table);
            if (GridManager.Instance != null) UpdateWorldPosition();
        }

        // El tablero de madera tiene margen transparente arriba (13 px) y abajo (8 px).
        // Acercar el asiento sin modificar la celda que usa AutoDetectAdjacentChairs.
        public Vector3 SeatOffset()
        {
            if (attachedTable == null || attachedTable.furnitureData == null ||
                attachedTable.furnitureData.furnitureID != "table_wood" ||
                furnitureData == null || furnitureData.furnitureID != "chair_wood") return Vector3.zero;
            if (rotationDegrees == 0) return Vector3.down * (14f / 32f);
            if (rotationDegrees == 180) return Vector3.up * (10f / 32f);
            return Vector3.zero;
        }

        /// <summary>
        /// Busca mesas adyacentes en las celdas vecinas (cardinales y diagonales) en la grilla
        /// y se vincula automáticamente si la mesa aún tiene capacidad disponible.
        /// Si la mesa más cercana está llena, la silla queda desvinculada pero orientada hacia ella.
        /// Si no hay mesa adyacente, queda desvinculada con orientación frontal por defecto.
        /// </summary>
        public void AutoDetectAdjacentTable()
        {
            if (GridManager.Instance == null)
            {
                EnsureDefaultFacingWhenUnlinked();
                return;
            }

            if (attachedTable != null && attachedTable.chairs.Contains(this)) return;

            // Limpiar referencia obsoleta (apunta a mesa pero ya no está registrada en ella).
            if (attachedTable != null && !attachedTable.chairs.Contains(this))
            {
                attachedTable = null;
            }

            int px = gridPosition.x;
            int py = gridPosition.y;

            // Revisar vecinos inmediatos (cardinales y diagonales)
            int[] dx = { 0, 0, 1, -1, 1, 1, -1, -1 };
            int[] dy = { 1, -1, 0, 0, 1, -1, 1, -1 };

            Table nearestTable = null;
            float nearestDist = float.MaxValue;
            List<Table> candidates = new List<Table>(4);

            for (int i = 0; i < dx.Length; i++)
            {
                var cell = GridManager.Instance.GetCell(px + dx[i], py + dy[i]);
                if (cell == null || !(cell.occupyingObject is Table table)) continue;
                if (candidates.Contains(table)) continue;

                candidates.Add(table);

                float centerX = table.gridPosition.x + (table.CurrentSizeX - 1) * 0.5f;
                float centerY = table.gridPosition.y + (table.CurrentSizeY - 1) * 0.5f;
                float dist = Mathf.Abs(centerX - px) + Mathf.Abs(centerY - py);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestTable = table;
                }
            }

            candidates.Sort((a, b) => DistanceToTableCenter(a, px, py).CompareTo(DistanceToTableCenter(b, px, py)));

            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].RegisterChair(this))
                {
                    return;
                }
            }

            // Ninguna mesa aceptó el registro (todas llenas) o no hay mesa adyacente.
            attachedTable = null;

            if (nearestTable != null)
            {
                // Mesa llena cercana: orientar hacia la más cercana pero permanecer desvinculada.
                UpdateChairFacing(nearestTable);
            }
            else
            {
                ApplyDefaultFacing();
            }
        }

        private static float DistanceToTableCenter(Table table, int px, int py)
        {
            float centerX = table.gridPosition.x + (table.CurrentSizeX - 1) * 0.5f;
            float centerY = table.gridPosition.y + (table.CurrentSizeY - 1) * 0.5f;
            return Mathf.Abs(centerX - px) + Mathf.Abs(centerY - py);
        }

        private void EnsureDefaultFacingWhenUnlinked()
        {
            if (attachedTable == null)
            {
                ApplyDefaultFacing();
            }
        }

        private void ApplyDefaultFacing()
        {
            // Orientación frontal por defecto válida (regla 4.7: nunca rotar transform en Z).
            ApplyRotationVisuals(0);
            if (GridManager.Instance != null) UpdateWorldPosition();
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

