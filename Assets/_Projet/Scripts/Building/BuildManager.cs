using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building
{
    public class BuildManager : MonoBehaviour
    {
        public static BuildManager Instance { get; private set; }

        [Header("State")]
        public bool isBuildMode = false;
        public FurnitureSO selectedFurniture;
        public int currentRotation = 0; // 0, 90, 180, 270

        [Header("Ghost Preview")]
        public GameObject ghostPreviewInstance;
        public Material validPlacementMaterial;
        public Material invalidPlacementMaterial;

        [Header("Runtime Furniture Tracking")]
        public List<GridObject> activeFurniture = new List<GridObject>();

        private GridObject movingObject = null;
        public GridObject MovingObject => movingObject;
        public bool HasSelection => selectedFurniture != null;
        public bool IsMovingExistingObject => movingObject != null;

        private Vector2Int currentHoverGrid;
        private bool isCurrentPosValid = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
            }
        }

        private void Start()
        {
            if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null)
            {
                RestoreFromSave(Save.SaveManager.Instance.CurrentSave);
            }
        }

        public void ToggleBuildMode()
        {
            SetBuildMode(!isBuildMode);
        }

        public void SetBuildMode(bool enable)
        {
            isBuildMode = enable;
            if (!isBuildMode)
            {
                CancelSelection();
            }
            GameEvents.TriggerBuildModeToggled(isBuildMode);
        }

        public void SelectFurnitureToBuild(FurnitureSO furniture)
        {
            if (!isBuildMode) SetBuildMode(true);

            selectedFurniture = furniture;
            movingObject = null;
            currentRotation = 0;
            CreateOrUpdateGhost();
        }

        public void StartMovingObject(GridObject obj)
        {
            if (obj == null || !obj.playerMovable || obj.furnitureData == null) return;

            // F15: No permitir mover mesas o sillas con comensales activos
            if (obj is VillaDelChef.Restaurant.Table table && (table.tableState != VillaDelChef.Restaurant.TableState.Available && table.tableState != VillaDelChef.Restaurant.TableState.Dirty))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("No puedes mover una mesa ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return;
            }
            if (obj is VillaDelChef.Restaurant.Chair chair && chair.isOccupied)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("No puedes mover una silla ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return;
            }

            if (!isBuildMode) SetBuildMode(true);

            // F15: Desvincular asociaciones antes de desplazar
            if (obj is VillaDelChef.Restaurant.Table tbl)
            {
                tbl.UnlinkAllChairs();
            }
            else if (obj is VillaDelChef.Restaurant.Chair chr && chr.attachedTable != null)
            {
                chr.attachedTable.UnregisterChair(chr);
            }

            movingObject = obj;
            selectedFurniture = obj.furnitureData;
            currentRotation = obj.rotationDegrees;

            obj.UnregisterFromGrid();
            obj.gameObject.SetActive(false);

            CreateOrUpdateGhost();
        }

        public void RotateSelection()
        {
            currentRotation = (currentRotation + 90) % 360;
            if (ghostPreviewInstance != null)
            {
                UpdateGhostVisuals();
                UpdateGhostPosition(currentHoverGrid);
            }
        }

        public void UpdateHoverPosition(Vector3 worldPos)
        {
            if (selectedFurniture == null && movingObject == null) return;
            if (GridManager.Instance == null) return;

            Vector2Int gridPos = GridManager.Instance.WorldToGrid(worldPos);
            currentHoverGrid = gridPos;
            UpdateGhostPosition(gridPos);
        }

        private void UpdateGhostPosition(Vector2Int gridPos)
        {
            if (ghostPreviewInstance == null || selectedFurniture == null) return;

            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.sizeX : selectedFurniture.sizeY;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.sizeY : selectedFurniture.sizeX;

            ghostPreviewInstance.transform.position = GridManager.Instance.GridToWorld(gridPos, sizeX, sizeY);

            bool areaAvailable = GridManager.Instance.IsAreaAvailable(gridPos.x, gridPos.y, sizeX, sizeY, movingObject);
            bool zoneAllowed = GridManager.Instance.IsAreaInAllowedZones(gridPos.x, gridPos.y, sizeX, sizeY, selectedFurniture.allowedZones);
            bool isAreaUnlocked = GridManager.Instance.IsAreaUnlocked(gridPos.x, gridPos.y, sizeX, sizeY);
            isCurrentPosValid = areaAvailable && zoneAllowed && isAreaUnlocked;

            // Update ghost tint / color
            SpriteRenderer[] renderers = ghostPreviewInstance.GetComponentsInChildren<SpriteRenderer>();
            Color tintColor = isCurrentPosValid ? new Color(0.2f, 1f, 0.3f, 0.65f) : new Color(1f, 0.2f, 0.2f, 0.65f);
            foreach (var r in renderers)
            {
                r.color = tintColor;
            }
        }

        public bool TryPlaceObject()
        {
            if (selectedFurniture == null) return false;
            if (!isCurrentPosValid) return false;

            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.sizeX : selectedFurniture.sizeY;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.sizeY : selectedFurniture.sizeX;

            // Verify navigation safety: do not block critical restaurant pathways (floors never block)
            if (selectedFurniture.category != FurnitureCategory.Piso && !ValidateNavigationSafety(currentHoverGrid.x, currentHoverGrid.y, sizeX, sizeY))
            {
                Debug.LogWarning("[BuildManager] Este objeto bloquearía el paso.");
                if (GridManager.Instance != null)
                {
                    Vector3 worldPos = GridManager.Instance.GridToWorld(currentHoverGrid, sizeX, sizeY);
                    VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("Este objeto bloquearía el paso.", worldPos + Vector3.up * 0.8f);
                }
                return false;
            }


            // If buying new object, check unlock level and economy
            if (movingObject == null)
            {
                // F24: Nivel de desbloqueo requerido
                int currentLevel = Progression.ProgressionManager.Instance != null ? Progression.ProgressionManager.Instance.CurrentLevel : 1;
                if (selectedFurniture.unlockLevel > currentLevel)
                {
                    Debug.LogWarning($"[BuildManager] Nivel insuficiente para comprar {selectedFurniture.furnitureName}. Requiere nivel {selectedFurniture.unlockLevel}, actual: {currentLevel}.");
                    if (GridManager.Instance != null)
                    {
                        Vector3 worldPos = GridManager.Instance.GridToWorld(currentHoverGrid, sizeX, sizeY);
                        VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning($"Requiere Nivel {selectedFurniture.unlockLevel}", worldPos + Vector3.up * 0.8f);
                    }
                    return false;
                }

                if (EconomyManager.Instance != null && !EconomyManager.Instance.HasCoins(selectedFurniture.cost))
                {
                    Debug.Log("[BuildManager] Not enough coins!");
                    return false;
                }
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.SpendCoins(selectedFurniture.cost);
                }
            }

            GridObject gridObj = null;

            if (movingObject != null)
            {
                movingObject.gameObject.SetActive(true);
                gridObj = movingObject;
                movingObject = null;
            }
            else
            {
                // F06: Fábrica funcional de mobiliario e interactuables
                gridObj = CreateFunctionalFurniture(selectedFurniture);
                if (gridObj != null)
                {
                    activeFurniture.Add(gridObj);
                }
            }

            if (gridObj != null)
            {
                gridObj.Setup(selectedFurniture, currentHoverGrid, currentRotation);

                // F15: Si es una mesa, escanear sillas contiguas; si es una silla, vincular a mesa
                if (gridObj is VillaDelChef.Restaurant.Table table)
                {
                    table.AutoDetectAdjacentChairs();
                }
                else if (gridObj is VillaDelChef.Restaurant.Chair chair)
                {
                    chair.AutoDetectAdjacentTable();
                }

                GameEvents.TriggerFurniturePlaced(selectedFurniture, currentHoverGrid);
                GameEvents.TriggerQuestProgressMade(QuestType.BuyFurniture, selectedFurniture.furnitureID, 1);
            }

            CancelSelection();
            return true;
        }

        public void SellObject(GridObject obj)
        {
            if (obj == null || obj.furnitureData == null) return;

            // F15: No permitir vender mesas o sillas ocupadas
            if (obj is VillaDelChef.Restaurant.Table table && (table.tableState != VillaDelChef.Restaurant.TableState.Available && table.tableState != VillaDelChef.Restaurant.TableState.Dirty))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("No puedes vender una mesa ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return;
            }
            if (obj is VillaDelChef.Restaurant.Chair chair && chair.isOccupied)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("No puedes vender una silla ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return;
            }

            // F15: Desvincular sillas antes de vender la mesa
            if (obj is VillaDelChef.Restaurant.Table tbl)
            {
                tbl.UnlinkAllChairs();
            }
            else if (obj is VillaDelChef.Restaurant.Chair chr && chr.attachedTable != null)
            {
                chr.attachedTable.UnregisterChair(chr);
            }

            int refund = obj.furnitureData.sellPrice;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(refund);
            }

            activeFurniture.Remove(obj);
            obj.UnregisterFromGrid();
            GameEvents.TriggerFurnitureSold(obj.furnitureData);
            Destroy(obj.gameObject);
        }

        public void CancelSelection()
        {
            if (movingObject != null)
            {
                movingObject.gameObject.SetActive(true);
                movingObject.RegisterWithGrid();
                movingObject.UpdateWorldPosition();

                if (movingObject is VillaDelChef.Restaurant.Table table)
                {
                    table.AutoDetectAdjacentChairs();
                }
                else if (movingObject is VillaDelChef.Restaurant.Chair chair)
                {
                    chair.AutoDetectAdjacentTable();
                }

                movingObject = null;
            }

            selectedFurniture = null;
            if (ghostPreviewInstance != null)
            {
                Destroy(ghostPreviewInstance);
                ghostPreviewInstance = null;
            }
        }

        /// <summary>
        /// F06: Fábrica funcional de mobiliario con componentes, colliders y registro según FurnitureCategory.
        /// </summary>
        public GridObject CreateFunctionalFurniture(FurnitureSO data)
        {
            if (data == null) return null;

            GameObject obj = null;
            if (data.prefab != null)
            {
                obj = Instantiate(data.prefab);
            }
            else
            {
                obj = new GameObject(data.furnitureName);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = data.shopIcon;
                sr.sortingOrder = 10;
            }

            GridObject gridObj = null;

            switch (data.category)
            {
                case FurnitureCategory.Mesa:
                    var table = obj.GetComponent<VillaDelChef.Restaurant.Table>() ?? obj.AddComponent<VillaDelChef.Restaurant.Table>();
                    var tCol = obj.GetComponent<BoxCollider2D>() ?? obj.AddComponent<BoxCollider2D>();
                    tCol.isTrigger = false;
                    gridObj = table;
                    break;

                case FurnitureCategory.Silla:
                    var chair = obj.GetComponent<VillaDelChef.Restaurant.Chair>() ?? obj.AddComponent<VillaDelChef.Restaurant.Chair>();
                    var cCol = obj.GetComponent<BoxCollider2D>() ?? obj.AddComponent<BoxCollider2D>();
                    cCol.isTrigger = false;
                    gridObj = chair;
                    break;

                case FurnitureCategory.Cocina:
                    var sCol = obj.GetComponent<BoxCollider2D>() ?? obj.AddComponent<BoxCollider2D>();
                    sCol.isTrigger = false;

                    string fid = data != null ? data.furnitureID.ToLowerInvariant() : "";
                    if (fid.Contains("microondas"))
                    {
                        var micro = obj.GetComponent<VillaDelChef.Cooking.MicrowaveStation>() ?? obj.AddComponent<VillaDelChef.Cooking.MicrowaveStation>();
                        micro.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();
                        gridObj = micro;
                    }
                    else if (fid.Contains("refrigerador") || fid.Contains("congelador"))
                    {
                        var cold = obj.GetComponent<VillaDelChef.Preservation.ColdStorageStation>() ?? obj.AddComponent<VillaDelChef.Preservation.ColdStorageStation>();
                        cold.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();
                        gridObj = cold;
                    }
                    else if (fid.Contains("fregadero") || fid.Contains("lavado"))
                    {
                        var wash = obj.GetComponent<VillaDelChef.Preservation.WashStation>() ?? obj.AddComponent<VillaDelChef.Preservation.WashStation>();
                        wash.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();
                        gridObj = wash;
                    }
                    else
                    {
                        var station = obj.GetComponent<VillaDelChef.Cooking.CookingStation>() ?? obj.AddComponent<VillaDelChef.Cooking.CookingStation>();
                        if (fid.Contains("parrilla")) station.stationType = StationType.Parrilla;
                        else if (fid.Contains("freidora")) station.stationType = StationType.Freidora;
                        else if (fid.Contains("horno_industrial")) station.stationType = StationType.HornoIndustrial;
                        else if (fid.Contains("horno")) station.stationType = StationType.Horno;
                        else if (fid.Contains("cafetera")) station.stationType = StationType.Cafetera;
                        else station.stationType = StationType.Cocina;
                        gridObj = station;
                    }
                    break;

                case FurnitureCategory.Sembradero:
                    var cropPlot = obj.GetComponent<VillaDelChef.Farming.CropPlot>() ?? obj.AddComponent<VillaDelChef.Farming.CropPlot>();
                    var cpCol = obj.GetComponent<BoxCollider2D>() ?? obj.AddComponent<BoxCollider2D>();
                    cpCol.isTrigger = false;
                    gridObj = cropPlot;
                    break;

                case FurnitureCategory.MesaEntrega:
                    var counter = obj.GetComponent<VillaDelChef.Restaurant.DeliveryCounter>() ?? obj.AddComponent<VillaDelChef.Restaurant.DeliveryCounter>();
                    var dcCol = obj.GetComponent<BoxCollider2D>() ?? obj.AddComponent<BoxCollider2D>();
                    dcCol.isTrigger = false;
                    gridObj = counter;
                    break;

                default:
                    gridObj = obj.GetComponent<GridObject>() ?? obj.AddComponent<GridObject>();
                    if (data.category != FurnitureCategory.Piso)
                    {
                        var col = obj.GetComponent<BoxCollider2D>() ?? obj.AddComponent<BoxCollider2D>();
                        col.isTrigger = false;
                    }
                    break;
            }

            return gridObj;
        }

        /// <summary>
        /// F04: Captura el mobiliario activo para persistencia en SaveData.
        /// </summary>
        public void PopulateSaveData(SaveData data)
        {
            if (data == null) return;
            if (data.placedFurniture == null)
            {
                data.placedFurniture = new List<PlacedFurnitureData>();
            }
            data.placedFurniture.Clear();

            int idIndex = 0;
            foreach (var item in activeFurniture)
            {
                if (item != null && item.furnitureData != null)
                {
                    data.placedFurniture.Add(new PlacedFurnitureData
                    {
                        furnitureID = item.furnitureData.furnitureID,
                        gridX = item.gridPosition.x,
                        gridY = item.gridPosition.y,
                        rotationDegrees = item.rotationDegrees,
                        instanceID = $"furn_{idIndex++}_{item.furnitureData.furnitureID}"
                    });
                }
            }
            data.hasSavedFurnitureLayout = true;
        }

        /// <summary>
        /// F04: Restaura el mobiliario desde SaveData preservando layout y asociaciones.
        /// </summary>
        public void RestoreFromSave(SaveData data)
        {
            if (data == null || !data.hasSavedFurnitureLayout || data.placedFurniture == null)
            {
                // Si aún no hay snapshot guardado, mantener layout inicial de la escena y vincular sillas
                foreach (var obj in activeFurniture)
                {
                    if (obj is VillaDelChef.Restaurant.Table table)
                    {
                        table.AutoDetectAdjacentChairs();
                    }
                }
                return;
            }

            // Destruir mobiliario dinámico existente para reconstruir fielmente el guardado
            for (int i = activeFurniture.Count - 1; i >= 0; i--)
            {
                var obj = activeFurniture[i];
                if (obj != null && obj.playerMovable)
                {
                    obj.UnregisterFromGrid();
                    Destroy(obj.gameObject);
                }
            }
            activeFurniture.Clear();

            // Reconstruir piezas guardadas
            foreach (var entry in data.placedFurniture)
            {
                if (entry == null || string.IsNullOrEmpty(entry.furnitureID)) continue;

                var furnSO = Resources.Load<FurnitureSO>($"Furniture/{entry.furnitureID}");
                if (furnSO == null)
                {
                    furnSO = Resources.Load<FurnitureSO>(entry.furnitureID);
                }

                if (furnSO != null)
                {
                    var gridObj = CreateFunctionalFurniture(furnSO);
                    if (gridObj != null)
                    {
                        activeFurniture.Add(gridObj);
                        gridObj.Setup(furnSO, new Vector2Int(entry.gridX, entry.gridY), entry.rotationDegrees);
                    }
                }
            }

            // Auto-vincular sillas y mesas reconstruidas
            foreach (var obj in activeFurniture)
            {
                if (obj is VillaDelChef.Restaurant.Table table)
                {
                    table.AutoDetectAdjacentChairs();
                }
            }
        }

        private void CreateOrUpdateGhost()
        {
            if (ghostPreviewInstance != null)
            {
                Destroy(ghostPreviewInstance);
            }

            if (selectedFurniture == null) return;

            ghostPreviewInstance = new GameObject("GhostPreview");
            SpriteRenderer sr = ghostPreviewInstance.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 100;
            UpdateGhostVisuals();
        }

        private void UpdateGhostVisuals()
        {
            if (ghostPreviewInstance == null || selectedFurniture == null) return;
            SpriteRenderer sr = ghostPreviewInstance.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) return;

            bool flipX;
            Sprite dirSprite = selectedFurniture.GetDirectionalSprite(currentRotation, out flipX);
            if (dirSprite != null)
            {
                sr.sprite = dirSprite;
                sr.flipX = flipX;
                ghostPreviewInstance.transform.rotation = Quaternion.identity;
            }
            else
            {
                sr.sprite = selectedFurniture.shopIcon;
                sr.flipX = false;
                ghostPreviewInstance.transform.rotation = Quaternion.Euler(0f, 0f, currentRotation);
            }
        }

        private bool ValidateNavigationSafety(int startX, int startY, int sizeX, int sizeY)
        {
            if (GridManager.Instance == null) return true;

            var previousWalkability = new Dictionary<GridCell, bool>();

            // Temporarily mark candidate cells as unwalkable and save EXACT prior state
            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    var cell = GridManager.Instance.GetCell(x, y);
                    if (cell != null && !previousWalkability.ContainsKey(cell))
                    {
                        previousWalkability[cell] = cell.isWalkable;
                        cell.isWalkable = false;
                    }
                }
            }

            bool isSafe = true;
            try
            {
                // 1. DeliveryCounter -> Table
                if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null)
                {
                    Vector2Int counterPos = VillaDelChef.Restaurant.DeliveryCounter.Instance.gridPosition;
                    foreach (var obj in activeFurniture)
                    {
                        if (obj is VillaDelChef.Restaurant.Table table && obj.gameObject.activeInHierarchy)
                        {
                            var path = Utilities.GridPathfinding.FindPath(counterPos, table.gridPosition);
                            if (path == null || path.Count == 0)
                            {
                                isSafe = false;
                                break;
                            }
                        }
                    }
                }

                // 2. Entrance -> Tables
                if (isSafe && VillaDelChef.Managers.CustomerManager.Instance != null)
                {
                    Vector2Int entrancePos = VillaDelChef.Managers.CustomerManager.Instance.entranceGridPos;
                    foreach (var obj in activeFurniture)
                    {
                        if (obj is VillaDelChef.Restaurant.Table table && obj.gameObject.activeInHierarchy)
                        {
                            var path = Utilities.GridPathfinding.FindPath(entrancePos, table.gridPosition);
                            if (path == null || path.Count == 0)
                            {
                                isSafe = false;
                                break;
                            }
                        }
                    }
                }

                // 3. Worker -> DeliveryCounter
                if (isSafe && VillaDelChef.Restaurant.DeliveryCounter.Instance != null)
                {
                    Vector2Int counterPos = VillaDelChef.Restaurant.DeliveryCounter.Instance.gridPosition;
                    var workers = UnityEngine.Object.FindObjectsByType<VillaDelChef.Workers.WorkerController>(FindObjectsInactive.Exclude);
                    if (workers != null && workers.Length > 0)
                    {
                        foreach (var w in workers)
                        {
                            if (w != null)
                            {
                                var path = Utilities.GridPathfinding.FindPath(w.idleGridPos, counterPos);
                                if (path == null || path.Count == 0)
                                {
                                    isSafe = false;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                // Restore candidate cells to their EXACT original values (never assume true)
                foreach (var kvp in previousWalkability)
                {
                    if (kvp.Key != null)
                    {
                        kvp.Key.isWalkable = kvp.Value;
                    }
                }
            }

            return isSafe;
        }
    }
}

