using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building
{
    public class GridObject : MonoBehaviour
    {
        [Header("Data Reference")]
        public FurnitureSO furnitureData;

        [Header("Placement State")]
        public Vector2Int gridPosition;
        public int rotationDegrees = 0; // 0, 90, 180, 270
        public string instanceID = "";
        public KitchenWorkSurface SurfaceHost { get; internal set; }
        public int SurfaceSlot { get; internal set; } = -1;
        public bool AwaitingSurface { get; internal set; }

        // Apoyo sobre un socket de FurnitureSocketHost (mesas, mesones, estantes...).
        // Es aditivo a SurfaceHost (que sigue siendo exclusivo de KitchenWorkSurface).
        public VillaDelChef.Restaurant.FurnitureSocketHost SocketSurfaceHost { get; internal set; }
        public string SocketSurfaceSlotId { get; internal set; }
        public bool IsOnSocketSurface => SocketSurfaceHost != null;


        [Header("Settings")]
        public bool blocksWalkability = true;
        public bool playerMovable = true;
        public int overrideSizeX = 1;
        public int overrideSizeY = 1;

        public int CurrentSizeX
        {
            get
            {
                if (SocketSurfaceHost != null)
                {
                    GridObject socketGrid = SocketSurfaceHost.HostGridObject;
                    if (socketGrid != null) return socketGrid.CurrentSizeX;
                }
                if(SurfaceHost!=null)return SurfaceHost.CurrentSizeX;
                int baseW = (furnitureData != null) ? furnitureData.GridWidth : Mathf.Max(1, overrideSizeX);
                int baseH = (furnitureData != null) ? furnitureData.GridDepth : Mathf.Max(1, overrideSizeY);
                return (rotationDegrees % 180 == 0) ? baseW : baseH;
            }
        }

        public int CurrentSizeY
        {
            get
            {
                if (SocketSurfaceHost != null)
                {
                    GridObject socketGrid = SocketSurfaceHost.HostGridObject;
                    if (socketGrid != null) return socketGrid.CurrentSizeY;
                }
                if(SurfaceHost!=null)return SurfaceHost.CurrentSizeY;
                int baseW = (furnitureData != null) ? furnitureData.GridWidth : Mathf.Max(1, overrideSizeX);
                int baseH = (furnitureData != null) ? furnitureData.GridDepth : Mathf.Max(1, overrideSizeY);
                return (rotationDegrees % 180 == 0) ? baseH : baseW;
            }
        }

        public virtual void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            this.furnitureData = data;
            bool wantsSurfaceSupport = KitchenModuleRules.IsCounterAppliance(data);
            AwaitingSurface = wantsSurfaceSupport && SurfaceHost == null && SocketSurfaceHost == null;
            this.playerMovable = true;
            this.gridPosition = pos;
            this.rotationDegrees = rotation;

            if (data != null && data.category == FurnitureCategory.Piso)
            {
                this.blocksWalkability = false;
                SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
                // Base restaurant floors use -50; the player's floor finish must sit above
                // that base layer while still remaining below every furniture sprite.
                if (sr != null) sr.sortingOrder = -25;
            }

            ApplyRotationVisuals(rotation);
            UpdateWorldPosition();
            RegisterWithGrid();
            KitchenFurniturePresentation.Ensure(this);
        }


        /// <summary>
        /// Aplica la rotación visualmente sin invertir la perspectiva 2D,
        /// cambiando al sprite direccional adecuado (frente, espalda, lado) o usando flipX.
        /// </summary>
        public virtual void ApplyRotationVisuals(int rotation)
        {
            this.rotationDegrees = rotation;
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();

            if (furnitureData != null)
            {
                bool flipX;
                Sprite dirSprite = furnitureData.GetDirectionalSprite(rotation, out flipX);
                if (dirSprite != null && sr != null)
                {
                    bool changed = sr.sprite != dirSprite || sr.flipX != flipX;
                    sr.sprite = dirSprite;
                    sr.flipX = flipX;
                    if (changed && GetComponent<KitchenFurniturePresentation>() != null)
                        KitchenFurniturePresentation.Ensure(this, "solo");
                    if (GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>() is var furnitureSocketHostRef && furnitureSocketHostRef != null) furnitureSocketHostRef.ApplyRotation(rotation);
                    transform.rotation = Quaternion.identity;
                    return;
                }
            }

            // Fallback para objetos sin sprites direccionales
            if (GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>() is var furnitureSocketHostRef2 && furnitureSocketHostRef2 != null) furnitureSocketHostRef2.ApplyRotation(rotation);
            transform.rotation = Quaternion.identity;
        }

        public virtual void SetupStatic(Vector2Int pos, int sizeX, int sizeY, bool blocks = true)
        {
            this.furnitureData = null;
            this.playerMovable = false;
            this.gridPosition = pos;
            this.overrideSizeX = sizeX;
            this.overrideSizeY = sizeY;
            this.rotationDegrees = 0;
            this.blocksWalkability = blocks;

            UpdateWorldPosition();
            RegisterWithGrid();
        }

        public void UpdateWorldPosition()
        {
            if (SocketSurfaceHost != null)
            {
                // El Transform del socket es el padre: conserva el desplazamiento local de apoyo
                // calculado por FurnitureSocketHost.PlaceInSlot. Solo se sincroniza la celda lógica.
                GridObject socketGrid = SocketSurfaceHost.HostGridObject;
                if (socketGrid != null) gridPosition = socketGrid.gridPosition;
                return;
            }
            if(SurfaceHost!=null){gridPosition=SurfaceHost.gridPosition;transform.position=SurfaceHost.Anchor(SurfaceSlot);return;}
            if (GridManager.Instance != null)
            {
                transform.position = GridManager.Instance.GridToWorld(gridPosition, CurrentSizeX, CurrentSizeY);
                if (this is VillaDelChef.Restaurant.Chair chair) transform.position += chair.SeatOffset();
            }
        }

        public void RegisterWithGrid()
        {
            if(SurfaceHost!=null||SocketSurfaceHost!=null||AwaitingSurface)return;
            // Floors are overlays: they never own a cell and never block furniture.
            if (furnitureData != null && furnitureData.category == FurnitureCategory.Piso) return;
            if (GridManager.Instance != null)
            {
                GridManager.Instance.SetOccupancy(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, this, blocksWalkability);
            }
        }

        public void UnregisterFromGrid()
        {
            if(SurfaceHost!=null||SocketSurfaceHost!=null||AwaitingSurface)return;
            // Floors never registered occupancy, so they must not clear another object's cell.
            if (furnitureData != null && furnitureData.category == FurnitureCategory.Piso) return;
            if (GridManager.Instance != null)
            {
                GridManager.Instance.ClearOccupancyForObject(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, this);
            }
        }

        /// <summary>
        /// Unión de los bounds visibles de los SpriteRenderer que pertenecen a este mueble
        /// (excluye ocupantes montados en sockets o superficies, que son GridObjects propios).
        /// Sirve para validar que el dibujo de un mueble no invade la casilla del vecino.
        /// </summary>
        public Bounds GetVisibleWorldBounds()
        {
            Bounds result = new Bounds(transform.position, Vector3.zero);
            bool hasBounds = false;
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                GridObject owner = sr.GetComponentInParent<GridObject>();
                if (owner != this) continue;
                if (!hasBounds)
                {
                    result = KitchenFurniturePresentation.DrawingBounds(sr);
                    hasBounds = true;
                }
                else
                {
                    result.Encapsulate(KitchenFurniturePresentation.DrawingBounds(sr));
                }
            }
            return result;
        }

        public bool IsBeingDestroyed { get; protected set; }
        internal bool RemovalPending { get; set; } // Venta o almacén antes de que Unity ejecute Destroy.

        public virtual void Rotate()
        {
            TryRotate();
        }

        public bool TryRotate()
        {
            int previousRotation = rotationDegrees;
            bool isFloor = furnitureData != null && furnitureData.category == FurnitureCategory.Piso;
            if (SocketSurfaceHost == null && SurfaceHost == null && !AwaitingSurface && !isFloor) UnregisterFromGrid();
            int nextRotation = (rotationDegrees + 90) % 360;
            rotationDegrees = nextRotation;

            if (GridManager.Instance != null && SocketSurfaceHost == null && SurfaceHost == null && !AwaitingSurface && !isFloor)
            {
                bool available = GridManager.Instance.IsAreaAvailable(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, this);
                bool unlocked = GridManager.Instance.IsAreaUnlocked(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY);
                bool allowed = furnitureData == null || GridManager.Instance.IsAreaInAllowedZones(
                    gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, furnitureData.allowedZones);
                bool isDoor = KitchenModuleRules.IsDoor(furnitureData);
                bool blocksPassage = !isFloor && BuildManager.Instance != null
                    && BuildManager.Instance.BlocksRestrictedPassage(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, allowDoorways: isDoor);
                bool outsideBuilding = !BuildManager.IsFurnitureAllowedInBuildingFootprint(
                    GridManager.Instance, furnitureData, gridPosition, CurrentSizeX, CurrentSizeY);
                bool seatOutside = furnitureData != null
                    && (furnitureData.category == FurnitureCategory.Mesa || furnitureData.category == FurnitureCategory.Silla)
                    && BuildManager.FootprintTouchesOutsideBuilding(GridManager.Instance, gridPosition, CurrentSizeX, CurrentSizeY);
                bool customerInFootprint = !isFloor && BuildManager.Instance != null
                    && BuildManager.HasCustomerInFootprint(GridManager.Instance, gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY);
                if (!available || !unlocked || !allowed || blocksPassage || outsideBuilding || seatOutside || customerInFootprint)
                {
                    rotationDegrees = previousRotation;
                    RegisterWithGrid();
                    return false;
                }
            }

            ApplyRotationVisuals(nextRotation);
            UpdateWorldPosition();
            RegisterWithGrid();
            KitchenFurniturePresentation.Ensure(this);
            return true;
        }

        protected virtual void OnDestroy()
        {
            IsBeingDestroyed = true;
            UnregisterFromGrid();
            if(SurfaceHost!=null)SurfaceHost.Detach(this);
            if (SocketSurfaceHost != null)
            {
                SocketSurfaceHost.ReleaseItem(gameObject);
                SocketSurfaceHost = null;
                SocketSurfaceSlotId = null;
            }
        }

        /// <summary>
        /// Asigna este objeto como ocupante de un socket de FurnitureSocketHost
        /// (apoyo sobre mesa, mesón, estante...). No registra ocupación de grilla:
        /// el mueble anfitrión sigue siendo el dueño de la huella.
        /// </summary>
        public void AssignSocketSurface(VillaDelChef.Restaurant.FurnitureSocketHost host, string slotId)
        {
            SocketSurfaceHost = host;
            SocketSurfaceSlotId = slotId;
            if (SurfaceHost != null) SurfaceHost.Detach(this);
            SurfaceHost = null;
            SurfaceSlot = -1;
            AwaitingSurface = false;
            if (host != null && host.HostGridObject != null)
            {
                gridPosition = host.HostGridObject.gridPosition;
            }
            var presentation = GetComponent<KitchenFurniturePresentation>();
            if (presentation != null) presentation.Refresh();
        }

        /// <summary>
        /// Desvincula el objeto de su socket de superficie sin destruirlo.
        /// Si era un aparato de cubierta queda a la espera de una nueva superficie.
        /// </summary>
        public void ClearSocketSurface(bool markAwaiting = true)
        {
            SocketSurfaceHost = null;
            SocketSurfaceSlotId = null;
            // IsCounterAppliance cubre también procesador/molino/frascos, que solo pueden
            // vivir apoyados en una cubierta aunque no declaren requiresWorkSurface.
            if (markAwaiting) AwaitingSurface = KitchenModuleRules.IsCounterAppliance(furnitureData);
        }
    }
}
