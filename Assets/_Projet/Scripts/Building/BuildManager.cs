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
        public bool isWorldRestoring { get; private set; } = false;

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
            else
            {
                EnsureStarterRestaurantSetup();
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

            if (movingObject != null)
            {
                CancelSelection();
            }

            selectedFurniture = furniture;
            movingObject = null;
            currentRotation = 0;
            CreateOrUpdateGhost();
        }

        public static bool HasPendingFurniture(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return false;
            if (Save.SaveManager.Instance?.CurrentSave?.pendingFurnitureToPlace == null) return false;
            var list = Save.SaveManager.Instance.CurrentSave.pendingFurnitureToPlace;
            if (list.Contains(furnitureID)) return true;
            string alias = GetFurnitureAlias(furnitureID);
            return !string.IsNullOrEmpty(alias) && list.Contains(alias);
        }

        public static int GetPendingCount(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return 0;
            if (Save.SaveManager.Instance?.CurrentSave?.pendingFurnitureToPlace == null) return 0;
            var list = Save.SaveManager.Instance.CurrentSave.pendingFurnitureToPlace;
            int count = 0;
            string alias = GetFurnitureAlias(furnitureID);
            foreach (var id in list)
            {
                if (id == furnitureID || (!string.IsNullOrEmpty(alias) && id == alias)) count++;
            }
            return count;
        }

        public static bool ConsumePendingFurniture(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return false;
            if (Save.SaveManager.Instance?.CurrentSave?.pendingFurnitureToPlace == null) return false;
            var list = Save.SaveManager.Instance.CurrentSave.pendingFurnitureToPlace;
            if (list.Remove(furnitureID))
            {
                Save.SaveManager.Instance.MarkDirty();
                return true;
            }
            string alias = GetFurnitureAlias(furnitureID);
            if (!string.IsNullOrEmpty(alias) && list.Remove(alias))
            {
                Save.SaveManager.Instance.MarkDirty();
                return true;
            }
            return false;
        }

        public static string GetFurnitureAlias(string fid)
        {
            switch (fid)
            {
                case "stove_01": return "station_cocina";
                case "station_cocina": return "stove_01";
                case "grill_01": return "station_parrilla";
                case "station_parrilla": return "grill_01";
                default: return null;
            }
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
            if (obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("Termina la cocina y despeja el mesón antes de mover o vender.", obj.transform.position + Vector3.up);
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


            bool isPlacingPending = false;

            // If buying new object, check unlock level and economy
            if (movingObject == null)
            {
                if (HasPendingFurniture(selectedFurniture.furnitureID))
                {
                    // Caso 1: Colocar una unidad previamente adquirida (costo ya abonado)
                    isPlacingPending = true;
                }
                else
                {
                    // Caso 2: Comprar directamente desde el catálogo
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
                    if (EconomyManager.Instance != null && !EconomyManager.Instance.SpendCoins(selectedFurniture.cost))
                    {
                        return false;
                    }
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
                if (string.IsNullOrEmpty(gridObj.instanceID))
                {
                    gridObj.instanceID = System.Guid.NewGuid().ToString("N");
                }

                // F15: Si es una mesa, escanear sillas contiguas; si es una silla, vincular a mesa
                if (gridObj is VillaDelChef.Restaurant.Table table)
                {
                    table.AutoDetectAdjacentChairs();
                }
                else if (gridObj is VillaDelChef.Restaurant.Chair chair)
                {
                    chair.AutoDetectAdjacentTable();
                }

                // Consume pending item ONLY after successful placement
                if (isPlacingPending)
                {
                    ConsumePendingFurniture(selectedFurniture.furnitureID);
                }

                Save.SaveManager.Instance?.MarkDirty();
                GameEvents.TriggerFurniturePlaced(selectedFurniture, currentHoverGrid);
                GameEvents.TriggerQuestProgressMade(QuestType.BuyFurniture, selectedFurniture.furnitureID, 1);
                CancelSelection();
                VillaDelChef.UI.BuildUI.Instance?.PopulateCatalog();
                return true;
            }
            else
            {
                // Revert direct purchase if object creation failed
                if (!isPlacingPending && movingObject == null && EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCoins(selectedFurniture.cost);
                }
                return false;
            }
        }

        public void SellObject(GridObject obj)
        {
            if (obj == null || obj.furnitureData == null) return;

            if (obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("Termina la cocina y despeja el mesón antes de mover o vender.", obj.transform.position + Vector3.up);
                return;
            }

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
        /// <summary>
        /// F06: Fábrica funcional de mobiliario con componentes, colliders y registro según FurnitureCategory.
        /// </summary>
        private static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            if (target == null) return null;
            T comp = target.GetComponent<T>();
            if (comp == null) comp = target.AddComponent<T>();
            return comp;
        }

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

            // Si el objeto instanciado desde prefab tiene un GridObject genérico base, removerlo
            // para evitar componentes GridObject duplicados al añadir componentes especializados (R03)
            var baseGrid = obj.GetComponent<GridObject>();
            if (baseGrid != null && baseGrid.GetType() == typeof(GridObject) && data.category != FurnitureCategory.Piso && data.category != FurnitureCategory.Decoracion)
            {
                DestroyImmediate(baseGrid);
            }

            GridObject gridObj = null;

            switch (data.category)
            {
                case FurnitureCategory.Mesa:
                    var table = GetOrAddComponent<VillaDelChef.Restaurant.Table>(obj);
                    var tCol = GetOrAddComponent<BoxCollider2D>(obj);
                    tCol.isTrigger = false;
                    gridObj = table;
                    break;

                case FurnitureCategory.Silla:
                    var chair = GetOrAddComponent<VillaDelChef.Restaurant.Chair>(obj);
                    var cCol = GetOrAddComponent<BoxCollider2D>(obj);
                    cCol.isTrigger = false;
                    gridObj = chair;
                    break;

                case FurnitureCategory.EstacionCrafting:
                    var craftCol = GetOrAddComponent<BoxCollider2D>(obj);
                    craftCol.isTrigger = false;
                    var craftStation = GetOrAddComponent<VillaDelChef.Crafting.CraftingStation>(obj);
                    craftStation.stationName = data.furnitureName;
                    craftStation.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();

                    string cid = data.furnitureID.ToLowerInvariant();
                    if (cid == "station_molino" || cid.Contains("molino") || cid.Contains("mill")) craftStation.stationType = CraftingStationType.Molino;
                    else if (cid == "station_mesaamasado" || cid.Contains("amasado") || cid.Contains("dough")) craftStation.stationType = CraftingStationType.MesaAmasado;
                    else if (cid == "station_procesador" || cid.Contains("procesador") || cid.Contains("processor")) craftStation.stationType = CraftingStationType.Procesador;
                    else if (cid == "station_prensalactea" || cid.Contains("prensa") || cid.Contains("lactea") || cid.Contains("cheese")) craftStation.stationType = CraftingStationType.PrensaLactea;
                    else if (cid == "station_marmitadulce" || cid.Contains("marmita") || cid.Contains("dulce") || cid.Contains("pot")) craftStation.stationType = CraftingStationType.MarmitaDulce;
                    else craftStation.stationType = CraftingStationType.Molino;

                    gridObj = craftStation;
                    break;

                case FurnitureCategory.Cocina:
                    var sCol = GetOrAddComponent<BoxCollider2D>(obj);
                    sCol.isTrigger = false;

                    string fid = data.furnitureID.ToLowerInvariant();
                    if (fid == "station_microondas" || fid.Contains("microondas"))
                    {
                        var micro = GetOrAddComponent<VillaDelChef.Cooking.MicrowaveStation>(obj);
                        micro.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();
                        micro.stationData = Resources.Load<StationSO>("Stations/station_microondas");
                        gridObj = micro;
                    }
                    else if (fid == "station_refrigerador" || fid == "station_congelador" || fid.Contains("refrigerador") || fid.Contains("congelador"))
                    {
                        var cold = GetOrAddComponent<VillaDelChef.Preservation.ColdStorageStation>(obj);
                        cold.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();
                        string soName = (fid == "station_congelador" || fid.Contains("congelador")) ? "Stations/station_congelador" : "Stations/station_refrigerador";
                        cold.stationData = Resources.Load<StationSO>(soName);
                        gridObj = cold;
                    }
                    else if (fid == "station_fregadero" || fid.Contains("fregadero") || fid.Contains("lavado"))
                    {
                        var wash = GetOrAddComponent<VillaDelChef.Preservation.WashStation>(obj);
                        wash.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();
                        wash.stationData = Resources.Load<StationSO>("Stations/station_fregadero");
                        gridObj = wash;
                    }
                    else
                    {
                        var station = GetOrAddComponent<VillaDelChef.Cooking.CookingStation>(obj);
                        if (fid == "station_parrilla" || fid == "grill_01" || fid.Contains("parrilla") || fid.Contains("grill"))
                        {
                            station.stationType = StationType.Parrilla;
                            station.stationData = Resources.Load<StationSO>("Stations/station_parrilla");
                        }
                        else if (fid == "station_freidora" || fid.Contains("freidora") || fid.Contains("fryer"))
                        {
                            station.stationType = StationType.Freidora;
                            station.stationData = Resources.Load<StationSO>("Stations/station_freidora");
                        }
                        else if (fid == "station_horno_industrial" || fid.Contains("horno_industrial"))
                        {
                            station.stationType = StationType.HornoIndustrial;
                            station.stationData = Resources.Load<StationSO>("Stations/station_horno_industrial");
                        }
                        else if (fid == "station_horno" || fid.Contains("horno") || fid.Contains("oven"))
                        {
                            station.stationType = StationType.Horno;
                            station.stationData = Resources.Load<StationSO>("Stations/station_horno");
                        }
                        else if (fid == "station_cafetera" || fid.Contains("cafetera"))
                        {
                            station.stationType = StationType.Cafetera;
                            station.stationData = Resources.Load<StationSO>("Stations/station_cafetera");
                        }
                        else
                        {
                            station.stationType = StationType.Cocina;
                            station.stationData = Resources.Load<StationSO>("Stations/station_cocina");
                        }
                        gridObj = station;
                    }
                    break;

                case FurnitureCategory.Sembradero:
                    var cropPlot = GetOrAddComponent<VillaDelChef.Farming.CropPlot>(obj);
                    var cpCol = GetOrAddComponent<BoxCollider2D>(obj);
                    cpCol.isTrigger = false;

                    cropPlot.EnsureVisualComponents();

                    if (VillaDelChef.Managers.FarmingManager.Instance != null)
                    {
                        VillaDelChef.Managers.FarmingManager.Instance.RegisterPlot(cropPlot);
                    }
                    gridObj = cropPlot;
                    break;

                case FurnitureCategory.MesaEntrega:
                    var counter = GetOrAddComponent<VillaDelChef.Restaurant.DeliveryCounter>(obj);
                    var dcCol = GetOrAddComponent<BoxCollider2D>(obj);
                    dcCol.isTrigger = false;
                    gridObj = counter;
                    break;

                default:
                    gridObj = GetOrAddComponent<GridObject>(obj);
                    if (data.category != FurnitureCategory.Piso)
                    {
                        var col = GetOrAddComponent<BoxCollider2D>(obj);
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
            if (isWorldRestoring)
            {
                Debug.LogWarning("[BuildManager] Restauración de mundo en progreso. Omitiendo captura de mobiliario para prevenir snapshot vacío.");
                return;
            }

            if (activeFurniture == null)
            {
                activeFurniture = new List<GridObject>();
            }

            // Si activeFurniture está vacío en una escena jugable, asegurar registro o starter setup antes de serializar
            if (activeFurniture.Count == 0)
            {
                EnsureSceneFurnitureRegistered();
                if (activeFurniture.Count == 0)
                {
                    EnsureStarterRestaurantSetup();
                }
            }

            if (data.placedFurniture == null)
            {
                data.placedFurniture = new List<PlacedFurnitureData>();
            }
            data.placedFurniture.Clear();

            foreach (var item in activeFurniture)
            {
                if (item == null) continue;

                // Auto-resolver furnitureData si es nulo para objetos de escena
                if (item.furnitureData == null)
                {
                    item.furnitureData = ResolveMissingFurnitureData(item);
                }

                if (item.furnitureData != null)
                {
                    // R04: Identidad estable por instancia (no regenerar IDs basados en índices volátiles)
                    if (string.IsNullOrEmpty(item.instanceID))
                    {
                        item.instanceID = System.Guid.NewGuid().ToString("N");
                    }

                    bool tableIsDirty = false;
                    if (item is VillaDelChef.Restaurant.Table tbl)
                    {
                        tableIsDirty = (tbl.tableState == VillaDelChef.Restaurant.TableState.Dirty || tbl.needsCleaning);
                    }

                    data.placedFurniture.Add(new PlacedFurnitureData
                    {
                        furnitureID = item.furnitureData.furnitureID,
                        gridX = item.gridPosition.x,
                        gridY = item.gridPosition.y,
                        rotationDegrees = item.rotationDegrees,
                        instanceID = item.instanceID,
                        isDirty = tableIsDirty
                    });
                }
            }
            data.hasSavedFurnitureLayout = true;
        }

        public static FurnitureSO ResolveMissingFurnitureData(GridObject item)
        {
            if (item == null) return null;

            if (item is VillaDelChef.Cooking.MicrowaveStation) return Resources.Load<FurnitureSO>("Furniture/station_microondas");
            if (item is VillaDelChef.Preservation.WashStation) return Resources.Load<FurnitureSO>("Furniture/station_fregadero");
            if (item is VillaDelChef.Preservation.ColdStorageStation cold)
            {
                if (cold.name.ToLower().Contains("congelador") || (cold.stationData != null && cold.stationData.stationType == StationType.Congelador))
                    return Resources.Load<FurnitureSO>("Furniture/station_congelador");
                return Resources.Load<FurnitureSO>("Furniture/station_refrigerador");
            }
            if (item is VillaDelChef.Cooking.CookingStation cs)
            {
                switch (cs.stationType)
                {
                    case StationType.Cocina: return Resources.Load<FurnitureSO>("Furniture/stove_01");
                    case StationType.Parrilla: return Resources.Load<FurnitureSO>("Furniture/grill_01");
                    case StationType.Horno: return Resources.Load<FurnitureSO>("Furniture/station_horno");
                    case StationType.HornoIndustrial: return Resources.Load<FurnitureSO>("Furniture/station_horno_industrial");
                    case StationType.Freidora: return Resources.Load<FurnitureSO>("Furniture/station_freidora");
                    default: return Resources.Load<FurnitureSO>("Furniture/stove_01");
                }
            }
            if (item is VillaDelChef.Crafting.CraftingStation craft)
            {
                switch (craft.stationType)
                {
                    case CraftingStationType.Molino: return Resources.Load<FurnitureSO>("Furniture/station_molino");
                    case CraftingStationType.MesaAmasado: return Resources.Load<FurnitureSO>("Furniture/station_mesaamasado");
                    case CraftingStationType.Procesador: return Resources.Load<FurnitureSO>("Furniture/station_procesador");
                    case CraftingStationType.PrensaLactea: return Resources.Load<FurnitureSO>("Furniture/station_prensalactea");
                    case CraftingStationType.MarmitaDulce: return Resources.Load<FurnitureSO>("Furniture/station_marmitadulce");
                }
            }
            if (item is VillaDelChef.Farming.CropPlot) return Resources.Load<FurnitureSO>("Furniture/crop_plot");
            if (item is VillaDelChef.Restaurant.DeliveryCounter) return Resources.Load<FurnitureSO>("Furniture/counter_delivery");
            if (item is VillaDelChef.Restaurant.Table) return Resources.Load<FurnitureSO>("Furniture/table_wood");
            if (item is VillaDelChef.Restaurant.Chair) return Resources.Load<FurnitureSO>("Furniture/chair_wood");

            return null;
        }

        /// <summary>
        /// F04 / R04: Restaura el mobiliario desde SaveData distinguiendo ausencia de snapshot,
        /// snapshot incompleto y asegurando siempre un restaurante funcional con cocina y mesas.
        /// </summary>
        public void RestoreFromSave(SaveData data)
        {
            if (data == null || !data.hasSavedFurnitureLayout || data.placedFurniture == null || data.placedFurniture.Count == 0)
            {
                // Snapshot vacío o nueva partida: asegurar que el mobiliario starter esté activo y registrado
                EnsureStarterRestaurantSetup();
                return;
            }

            isWorldRestoring = true;
            try
            {
                // Pre-validar si los muebles del snapshot se pueden resolver antes de destruir la escena
                List<System.Tuple<PlacedFurnitureData, FurnitureSO>> toReconstruct = new List<System.Tuple<PlacedFurnitureData, FurnitureSO>>();
                foreach (var entry in data.placedFurniture)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.furnitureID)) continue;
                    var furnSO = Resources.Load<FurnitureSO>($"Furniture/{entry.furnitureID}") 
                                 ?? Resources.Load<FurnitureSO>(entry.furnitureID)
                                 ?? NPC.VendorController.ResolvePlaceableFurniture(entry.furnitureID);
                    if (furnSO != null)
                    {
                        toReconstruct.Add(new System.Tuple<PlacedFurnitureData, FurnitureSO>(entry, furnSO));
                    }
                }

                // Snapshot incompleto: si algún mueble no se puede resolver, no destruir el mundo actual para prevenir pérdida
                if (toReconstruct.Count < data.placedFurniture.Count)
                {
                    Debug.LogWarning($"[BuildManager] Snapshot incompleto ({toReconstruct.Count}/{data.placedFurniture.Count} muebles resueltos). Abortando reconstrucción para prevenir pérdida de objetos.");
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

                // Reconstruir piezas resueltas
                foreach (var tuple in toReconstruct)
                {
                    var entry = tuple.Item1;
                    var furnSO = tuple.Item2;

                    var gridObj = CreateFunctionalFurniture(furnSO);
                    if (gridObj != null)
                    {
                        gridObj.instanceID = !string.IsNullOrEmpty(entry.instanceID) ? entry.instanceID : System.Guid.NewGuid().ToString("N");
                        activeFurniture.Add(gridObj);
                        gridObj.Setup(furnSO, new Vector2Int(entry.gridX, entry.gridY), entry.rotationDegrees);

                        if (gridObj is VillaDelChef.Restaurant.Table table && entry.isDirty)
                        {
                            table.MarkDirty();
                        }
                        else if (gridObj is VillaDelChef.Crafting.CraftingStation cs)
                        {
                            if (VillaDelChef.Managers.CraftingManager.Instance != null)
                            {
                                VillaDelChef.Managers.CraftingManager.Instance.RegisterStation(cs);
                            }
                        }
                        else if (gridObj is VillaDelChef.Cooking.CookingStation cookStation)
                        {
                            cookStation.RestoreStationState(data);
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
            finally
            {
                isWorldRestoring = false;
            }
        }

        public void EnsureSceneFurnitureRegistered()
        {
            if (activeFurniture == null) activeFurniture = new List<GridObject>();
            var sceneObjects = Object.FindObjectsByType<GridObject>();
            foreach (var obj in sceneObjects)
            {
                if (obj != null && !activeFurniture.Contains(obj))
                {
                    if (obj.furnitureData == null)
                    {
                        obj.furnitureData = ResolveMissingFurnitureData(obj);
                    }
                    obj.RegisterWithGrid();
                    activeFurniture.Add(obj);
                }
            }
        }

        public void EnsureStarterRestaurantSetup()
        {
            EnsureSceneFurnitureRegistered();

            bool hasTables = activeFurniture.Exists(f => f is VillaDelChef.Restaurant.Table);
            bool hasChairs = activeFurniture.Exists(f => f is VillaDelChef.Restaurant.Chair);
            bool hasStove = activeFurniture.Exists(f => f is VillaDelChef.Cooking.CookingStation);
            bool hasCounter = activeFurniture.Exists(f => f is VillaDelChef.Restaurant.DeliveryCounter);

            var tableSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
            var chairSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            var stoveSO = Resources.Load<FurnitureSO>("Furniture/stove_01");
            var grillSO = Resources.Load<FurnitureSO>("Furniture/grill_01");
            var ovenSO = Resources.Load<FurnitureSO>("Furniture/station_horno");
            var counterSO = Resources.Load<FurnitureSO>("Furniture/counter_delivery");

            // 1. Garantizar Mesas y Sillas en el comedor (área de madera parquet)
            if ((!hasTables || !hasChairs) && tableSO != null && chairSO != null)
            {
                Vector2Int[] tablePositions = new Vector2Int[]
                {
                    new Vector2Int(10, 8),
                    new Vector2Int(18, 8),
                    new Vector2Int(10, 12),
                    new Vector2Int(18, 12)
                };

                foreach (var pos in tablePositions)
                {
                    // Si ya existe una mesa en esa posición exacta, no duplicar
                    if (!activeFurniture.Exists(f => f is VillaDelChef.Restaurant.Table && f.gridPosition == pos))
                    {
                        var tbl = CreateFunctionalFurniture(tableSO);
                        if (tbl != null)
                        {
                            activeFurniture.Add(tbl);
                            tbl.Setup(tableSO, pos, 0);
                        }
                    }

                    // Sillas adyacentes a cada mesa (Norte, Sur, Este, Oeste)
                    Vector2Int[] chairSpots = new Vector2Int[]
                    {
                        new Vector2Int(pos.x - 1, pos.y),      // Izquierda (Oeste)
                        new Vector2Int(pos.x + 2, pos.y),      // Derecha (Este)
                        new Vector2Int(pos.x, pos.y - 1),      // Abajo (Sur)
                        new Vector2Int(pos.x, pos.y + 2)       // Arriba (Norte)
                    };
                    int[] chairRots = new int[] { 90, 270, 180, 0 };

                    for (int c = 0; c < chairSpots.Length; c++)
                    {
                        var cPos = chairSpots[c];
                        if (!activeFurniture.Exists(f => f is VillaDelChef.Restaurant.Chair && f.gridPosition == cPos))
                        {
                            var ch = CreateFunctionalFurniture(chairSO);
                            if (ch != null)
                            {
                                activeFurniture.Add(ch);
                                ch.Setup(chairSO, cPos, chairRots[c]);
                            }
                        }
                    }
                }
            }

            // 2. Garantizar Mostrador de Despacho (DeliveryCounter) separando cocina y salón
            if (!hasCounter && counterSO != null)
            {
                var cnt = CreateFunctionalFurniture(counterSO);
                if (cnt != null)
                {
                    activeFurniture.Add(cnt);
                    cnt.Setup(counterSO, new Vector2Int(15, 6), 0);
                }
            }

            // 3. Garantizar Estaciones de Cocina Esenciales (Estufa, Parrilla, Horno)
            if (!hasStove)
            {
                if (stoveSO != null && !activeFurniture.Exists(f => f is VillaDelChef.Cooking.CookingStation cs && cs.stationType == StationType.Cocina))
                {
                    var st = CreateFunctionalFurniture(stoveSO);
                    if (st != null) { activeFurniture.Add(st); st.Setup(stoveSO, new Vector2Int(11, 4), 0); }
                }
                if (grillSO != null && !activeFurniture.Exists(f => f is VillaDelChef.Cooking.CookingStation cs && cs.stationType == StationType.Parrilla))
                {
                    var gr = CreateFunctionalFurniture(grillSO);
                    if (gr != null) { activeFurniture.Add(gr); gr.Setup(grillSO, new Vector2Int(14, 4), 0); }
                }
                if (ovenSO != null && !activeFurniture.Exists(f => f is VillaDelChef.Cooking.CookingStation cs && cs.stationType == StationType.Horno))
                {
                    var ov = CreateFunctionalFurniture(ovenSO);
                    if (ov != null) { activeFurniture.Add(ov); ov.Setup(ovenSO, new Vector2Int(8, 4), 0); }
                }
            }

            // 4. Auto-detectar sillas adyacentes en todas las mesas
            foreach (var obj in activeFurniture)
            {
                if (obj is VillaDelChef.Restaurant.Table t)
                {
                    t.AutoDetectAdjacentChairs();
                }
            }

            // 5. Persistir inmediatamente el layout inicial en el guardado activo para evitar estados vacíos
            if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null && !isWorldRestoring)
            {
                PopulateSaveData(Save.SaveManager.Instance.CurrentSave);
                Save.SaveManager.Instance.SaveGame();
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
                            var path = Utilities.GridPathfinding.FindPath(counterPos, table);
                            if (path == null)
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
                            var path = Utilities.GridPathfinding.FindPath(entrancePos, table);
                            if (path == null)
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
                    var counter = VillaDelChef.Restaurant.DeliveryCounter.Instance;
                    var workers = UnityEngine.Object.FindObjectsByType<VillaDelChef.Workers.WorkerController>(FindObjectsInactive.Exclude);
                    if (workers != null && workers.Length > 0)
                    {
                        foreach (var w in workers)
                        {
                            if (w != null)
                            {
                                var path = Utilities.GridPathfinding.FindPath(w.idleGridPos, counter);
                                if (path == null)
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

