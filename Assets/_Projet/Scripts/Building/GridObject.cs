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


        [Header("Settings")]
        public bool blocksWalkability = true;
        public bool playerMovable = true;
        public int overrideSizeX = 1;
        public int overrideSizeY = 1;

        public int CurrentSizeX
        {
            get
            {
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
                if(SurfaceHost!=null)return SurfaceHost.CurrentSizeY;
                int baseW = (furnitureData != null) ? furnitureData.GridWidth : Mathf.Max(1, overrideSizeX);
                int baseH = (furnitureData != null) ? furnitureData.GridDepth : Mathf.Max(1, overrideSizeY);
                return (rotationDegrees % 180 == 0) ? baseH : baseW;
            }
        }

        public virtual void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            this.furnitureData = data;
            AwaitingSurface = KitchenModuleRules.IsCountertop(data) && SurfaceHost == null;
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
                    sr.sprite = dirSprite;
                    sr.flipX = flipX;
                    GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>()?.ApplyRotation(rotation);
                    transform.rotation = Quaternion.identity;
                    return;
                }
            }

            // Fallback para objetos sin sprites direccionales
            GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>()?.ApplyRotation(rotation);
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
            if(SurfaceHost!=null){gridPosition=SurfaceHost.gridPosition;transform.position=SurfaceHost.Anchor(SurfaceSlot);return;}
            if (GridManager.Instance != null)
            {
                transform.position = GridManager.Instance.GridToWorld(gridPosition, CurrentSizeX, CurrentSizeY);
            }
        }

        public void RegisterWithGrid()
        {
            if(SurfaceHost!=null||AwaitingSurface)return;
            // Floors are overlays: they never own a cell and never block furniture.
            if (furnitureData != null && furnitureData.category == FurnitureCategory.Piso) return;
            if (GridManager.Instance != null)
            {
                GridManager.Instance.SetOccupancy(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, this, blocksWalkability);
            }
        }

        public void UnregisterFromGrid()
        {
            if(SurfaceHost!=null||AwaitingSurface)return;
            // Floors never registered occupancy, so they must not clear another object's cell.
            if (furnitureData != null && furnitureData.category == FurnitureCategory.Piso) return;
            if (GridManager.Instance != null)
            {
                GridManager.Instance.ClearOccupancyForObject(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, this);
            }
        }

        public bool IsBeingDestroyed { get; protected set; }

        public virtual void Rotate()
        {
            TryRotate();
        }

        public bool TryRotate()
        {
            int previousRotation = rotationDegrees;
            bool isFloor = furnitureData != null && furnitureData.category == FurnitureCategory.Piso;
            if (SurfaceHost == null && !AwaitingSurface && !isFloor) UnregisterFromGrid();
            int nextRotation = (rotationDegrees + 90) % 360;
            rotationDegrees = nextRotation;

            if (GridManager.Instance != null && SurfaceHost == null && !AwaitingSurface && !isFloor)
            {
                bool available = GridManager.Instance.IsAreaAvailable(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, this);
                bool unlocked = GridManager.Instance.IsAreaUnlocked(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY);
                bool allowed = furnitureData == null || GridManager.Instance.IsAreaInAllowedZones(
                    gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, furnitureData.allowedZones);
                if (!available || !unlocked || !allowed)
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
        }
    }
}
