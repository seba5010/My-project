using System.Collections.Generic;
using System.Linq;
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

        public const int KitchenCorridorMinY = 2;
        public const int KitchenCorridorMaxY = 4;
        public const int BuildGridSortingOrder = -10;
        public const float BuildGridLineWidth = 0.035f;
        public static readonly Color BuildGridLineColor = new Color(1f, 1f, 1f, 0.28f);
        public static readonly Color ValidGhostTint = new Color(0.2f, 1f, 0.3f, 0.65f);
        public static readonly Color InvalidGhostTint = new Color(1f, 0.2f, 0.2f, 0.65f);

        private GameObject buildGridOverlay;
        private Material buildGridLineMaterial;
        private int cachedGridWidth = -1;
        private int cachedGridHeight = -1;
        private float cachedGridCellSize = -1f;
        private Vector2 cachedGridOrigin;

        public GameObject BuildGridOverlay => buildGridOverlay;
        public bool IsBuildGridVisible => buildGridOverlay != null && buildGridOverlay.activeSelf;

        [Header("Runtime Furniture Tracking")]
        public List<GridObject> activeFurniture = new List<GridObject>();

        private GridObject movingObject = null;
        public GridObject MovingObject => movingObject;
        public bool HasSelection => selectedFurniture != null;
        public bool IsMovingExistingObject => movingObject != null;

        private Vector2Int currentHoverGrid;
        private bool isCurrentPosValid = false;
        public bool IsCurrentPosValid => isCurrentPosValid;

        private bool furnitureLayoutInitialized = false;
        public bool FurnitureLayoutInitialized => furnitureLayoutInitialized;

        private System.Collections.IEnumerator MigrateSurfacesNextFrame()
        {
            // Wait for BuildManager.InitializeFurnitureLayout(); the starter layout or the
            // saved snapshot must exist before any support is created.
            while (!furnitureLayoutInitialized) yield return null;
            EnsureAllCountertopSupports();
        }
        private void OnEnable(){StartCoroutine(MigrateSurfacesNextFrame());}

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

        private void OnDisable()
        {
            if (buildGridOverlay != null)
            {
                buildGridOverlay.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (buildGridOverlay != null)
            {
                DestroyBuildObject(buildGridOverlay);
                buildGridOverlay = null;
            }
            if (buildGridLineMaterial != null)
            {
                DestroyBuildObject(buildGridLineMaterial);
                buildGridLineMaterial = null;
            }
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            StartCoroutine(InitializeLayoutAfterBootstrap());
        }

        private System.Collections.IEnumerator InitializeLayoutAfterBootstrap()
        {
            // RestaurantBootstrap registers functional scene objects in its own Start().
            // Waiting one frame removes the undefined execution-order race and guarantees
            // that legacy/continue decisions see everything exactly once.
            yield return null;
            InitializeFurnitureLayout();
        }

        /// <summary>
        /// Decide una sola vez entre partida nueva, continuación con snapshot y adopción
        /// de una partida antigua. Nunca reorganiza una partida existente.
        /// </summary>
        public void InitializeFurnitureLayout()
        {
            if (furnitureLayoutInitialized) return;
            furnitureLayoutInitialized = true;

            var saves = Save.SaveManager.Instance;
            SaveData save = saves != null ? saves.CurrentSave : null;

            if (save == null)
            {
                ApplyNewGameStarterLayout(null);
                return;
            }

            bool hasSnapshot = save.hasSavedFurnitureLayout
                && save.placedFurniture != null
                && save.placedFurniture.Count > 0;

            if (hasSnapshot)
            {
                RestoreFromSave(save);
                if (!save.starterLayoutInitialized)
                {
                    save.starterLayoutInitialized = true;
                    save.starterLayoutVersion = KitchenLayoutPlan.Version;
                    saves.MarkDirty();
                }
                return;
            }

            if (save.starterLayoutInitialized)
            {
                // Partida existente sin snapshot (p. ej. guardado antiguo o venta total).
                // Se conserva el estado actual; NO se ejecuta el organizador.
                EnsureSceneFurnitureRegistered(true);
                EnsureAllCountertopSupports();
                PopulateSaveData(save);
                return;
            }

            ApplyNewGameStarterLayout(save);
        }

        private void ApplyNewGameStarterLayout(SaveData save)
        {
            ApplyStarterKitchenLayout();
            EnsureStarterDiningSet();
            MovePlayerToStarterSpawn();
            EnsureAllCountertopSupports();

            foreach (var obj in activeFurniture)
            {
                if (obj is VillaDelChef.Restaurant.Table table) table.AutoDetectAdjacentChairs();
            }

            if (save != null)
            {
                save.starterLayoutInitialized = true;
                save.starterLayoutVersion = KitchenLayoutPlan.Version;
                PopulateSaveData(save);
                var saves = Save.SaveManager.Instance;
                if (saves != null)
                {
                    saves.MarkDirty();
                    saves.SaveGame();
                }
            }

            Debug.Log("[BuildManager] Cocina inicial organizada una sola vez. El jugador conserva el control total del layout.");
        }

        /// <summary>
        /// R1 / R37: El modo construcción solo está permitido dentro del restaurante (02_Restaurant),
        /// nunca en la ciudad (05_Vicuna) ni en interiores de tienda (04_ShopInterior).
        /// </summary>
        public static bool IsBuildModeAllowedInActiveScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.CitySceneName, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.ShopInteriorSceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return true;
        }

        public void ToggleBuildMode()
        {
            if (!isBuildMode && !IsBuildModeAllowedInActiveScene())
            {
                SetBuildMode(false);
                return;
            }
            SetBuildMode(!isBuildMode);
        }

        public void SetBuildMode(bool enable)
        {
            if (enable && !IsBuildModeAllowedInActiveScene())
            {
                enable = false;
                Debug.Log("[BuildManager] Modo construcción bloqueado fuera de 02_Restaurant (R1 / R37).");
            }
            isBuildMode = enable;
            if (!isBuildMode)
            {
                CancelSelection();
            }
            RefreshBuildGridOverlay();
            GameEvents.TriggerBuildModeToggled(isBuildMode);
        }

        public void RefreshBuildGridOverlay()
        {
            if (!isBuildMode)
            {
                if (buildGridOverlay != null)
                {
                    buildGridOverlay.SetActive(false);
                }
                return;
            }

            var grid = GridManager.Instance;
            if (grid == null || grid.gridWidth <= 0 || grid.gridHeight <= 0 || grid.cellSize <= 0f)
            {
                if (buildGridOverlay != null)
                {
                    buildGridOverlay.SetActive(false);
                }
                return;
            }

            bool needsRebuild = buildGridOverlay == null
                || cachedGridWidth != grid.gridWidth
                || cachedGridHeight != grid.gridHeight
                || !Mathf.Approximately(cachedGridCellSize, grid.cellSize)
                || cachedGridOrigin != grid.gridOrigin;

            if (needsRebuild)
            {
                RebuildBuildGridOverlay(grid);
            }

            if (buildGridOverlay != null)
            {
                buildGridOverlay.SetActive(true);
            }
        }

        private void RebuildBuildGridOverlay(GridManager grid)
        {
            if (buildGridOverlay != null)
            {
                DestroyBuildObject(buildGridOverlay);
                buildGridOverlay = null;
            }

            buildGridOverlay = new GameObject("BuildGridOverlay");
            buildGridOverlay.transform.SetParent(transform, false);

            if (buildGridLineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    buildGridLineMaterial = new Material(shader);
                    buildGridLineMaterial.hideFlags = HideFlags.DontSave;
                }
            }

            float minX = grid.gridOrigin.x;
            float maxX = grid.gridOrigin.x + grid.gridWidth * grid.cellSize;
            float minY = grid.gridOrigin.y;
            float maxY = grid.gridOrigin.y + grid.gridHeight * grid.cellSize;

            for (int x = 0; x <= grid.gridWidth; x++)
            {
                float wx = minX + x * grid.cellSize;
                CreateBuildGridLine(
                    $"GridLine_V_{x}",
                    new Vector3(wx, minY, 0f),
                    new Vector3(wx, maxY, 0f));
            }

            for (int y = 0; y <= grid.gridHeight; y++)
            {
                float wy = minY + y * grid.cellSize;
                CreateBuildGridLine(
                    $"GridLine_H_{y}",
                    new Vector3(minX, wy, 0f),
                    new Vector3(maxX, wy, 0f));
            }

            cachedGridWidth = grid.gridWidth;
            cachedGridHeight = grid.gridHeight;
            cachedGridCellSize = grid.cellSize;
            cachedGridOrigin = grid.gridOrigin;
        }

        private void CreateBuildGridLine(string lineName, Vector3 start, Vector3 end)
        {
            var lineGO = new GameObject(lineName);
            lineGO.transform.SetParent(buildGridOverlay.transform, false);

            var lr = lineGO.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = BuildGridLineWidth;
            lr.endWidth = BuildGridLineWidth;
            lr.startColor = BuildGridLineColor;
            lr.endColor = BuildGridLineColor;
            lr.sortingOrder = BuildGridSortingOrder;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 0;
            if (buildGridLineMaterial != null)
            {
                lr.sharedMaterial = buildGridLineMaterial;
            }
        }

        public bool BlocksRestrictedPassage(int startX, int startY, int sizeX, int sizeY)
        {
            var grid = GridManager.Instance;
            if (grid == null) return false;

            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (IsKitchenCentralCorridorCell(grid, x, y)) return true;
                    if (IsDiningDoorwayCell(x, y)) return true;
                }
            }
            return false;
        }

        public static bool IsKitchenCentralCorridorCell(GridManager grid, int x, int y)
        {
            if (grid == null) return false;
            return grid.IsInsideKitchen(x, y) && y >= KitchenCorridorMinY && y <= KitchenCorridorMaxY;
        }

        public static bool IsDiningDoorwayCell(int x, int y)
        {
            // Puerta interior cocina <-> comedor (R15: x = 13, y = 5..7)
            if (x == 13 && y >= 5 && y <= 7) return true;
            // Puerta principal exterior <-> comedor (vano x = 14..17, y = 15..17)
            if (x >= 14 && x <= 17 && y >= 15 && y <= 17) return true;
            return false;
        }

        public void SelectFurnitureToBuild(FurnitureSO furniture)
        {
            if (!isBuildMode) SetBuildMode(true);

            selectedFurniture = furniture;
            movingObject = null;
            currentRotation = 0;
            CreateOrUpdateGhost();
        }

        private static readonly List<string> testPendingFurniture = new List<string>();

        private static List<string> ResolvePendingList()
        {
            var save = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                if (save.pendingFurnitureToPlace == null) save.pendingFurnitureToPlace = new List<string>();
                return save.pendingFurnitureToPlace;
            }
            return testPendingFurniture;
        }

        public static bool HasPendingFurniture(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return false;
            var list = ResolvePendingList();
            if (list == null) return false;
            if (list.Contains(furnitureID)) return true;
            string alias = GetFurnitureAlias(furnitureID);
            return !string.IsNullOrEmpty(alias) && list.Contains(alias);
        }

        public static int GetPendingCount(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return 0;
            var list = ResolvePendingList();
            if (list == null) return 0;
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
            var list = ResolvePendingList();
            if (list == null) return false;
            if (list.Remove(furnitureID))
            {
                Save.SaveManager.Instance?.MarkDirty();
                return true;
            }
            string alias = GetFurnitureAlias(furnitureID);
            if (!string.IsNullOrEmpty(alias) && list.Remove(alias))
            {
                Save.SaveManager.Instance?.MarkDirty();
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
            if(obj is KitchenWorkSurface surface&&surface.HasMounted){UI.FloatingTextManager.Instance?.ShowWarning("Retira primero los aparatos del mesón",obj.transform.position+Vector3.up);return;}

            var appliance = obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>();
            if ((appliance != null && appliance.BlocksBuilding) ||
                obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("Termina la cocina y despeja el mesón antes de mover o vender.", obj.transform.position + Vector3.up);
                return;
            }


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

            if(KitchenModuleRules.IsCountertop(selectedFurniture))
            {
                isCurrentPosValid=CountertopTarget(gridPos,out var host,out int slot,out var supportSize);
                float cell=GridManager.Instance.cellSize;
                var offset=(currentRotation%180==0?new Vector3(-supportSize.x*0.25f,0,0):new Vector3(0,-supportSize.y*0.25f,0))*cell+Vector3.up*cell*0.43f;
                ghostPreviewInstance.transform.position=host!=null?host.Anchor(slot):GridManager.Instance.GridToWorld(gridPos,supportSize.x,supportSize.y)+offset;
                var presentation = ghostPreviewInstance.GetComponent<KitchenFurniturePresentation>();
                if (presentation != null) presentation.PreviewSurface(host==null,supportSize,-offset);
                foreach(var renderer in ghostPreviewInstance.GetComponentsInChildren<SpriteRenderer>())renderer.color=isCurrentPosValid?new Color(0.2f,1,0.3f,0.65f):new Color(1,0.2f,0.2f,0.65f);
                return;
            }
            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.GridWidth : selectedFurniture.GridDepth;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.GridDepth : selectedFurniture.GridWidth;

            ghostPreviewInstance.transform.position = GridManager.Instance.GridToWorld(gridPos, sizeX, sizeY);

            bool isFloor = selectedFurniture.category == FurnitureCategory.Piso;
            bool isDoor = KitchenModuleRules.IsDoor(selectedFurniture);
            bool areaAvailable = isFloor
                ? IsFloorPlacementAreaValid(gridPos, sizeX, sizeY)
                : GridManager.Instance.IsAreaAvailable(gridPos.x, gridPos.y, sizeX, sizeY, movingObject);
            bool zoneAllowed = GridManager.Instance.IsAreaInAllowedZones(gridPos.x, gridPos.y, sizeX, sizeY, selectedFurniture.allowedZones);
            bool isAreaUnlocked = GridManager.Instance.IsAreaUnlocked(gridPos.x, gridPos.y, sizeX, sizeY);
            bool blocksPassage = !isFloor && !isDoor && BlocksRestrictedPassage(gridPos.x, gridPos.y, sizeX, sizeY);
            isCurrentPosValid = areaAvailable && zoneAllowed && isAreaUnlocked && !blocksPassage;

            // Update ghost tint / color
            SpriteRenderer[] renderers = ghostPreviewInstance.GetComponentsInChildren<SpriteRenderer>();
            Color tintColor = isCurrentPosValid ? ValidGhostTint : InvalidGhostTint;
            foreach (var r in renderers)
            {
                r.color = tintColor;
            }
        }

        public bool TryPlaceObject()
        {
            if (selectedFurniture == null) return false;
            if (!isCurrentPosValid) return false;
            if(KitchenModuleRules.IsCountertop(selectedFurniture))return TryPlaceCountertop();

            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.GridWidth : selectedFurniture.GridDepth;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.GridDepth : selectedFurniture.GridWidth;

            // Verify navigation safety: do not block critical restaurant pathways (floors and doors never block)
            if (selectedFurniture.category != FurnitureCategory.Piso && !KitchenModuleRules.IsDoor(selectedFurniture) && !ValidateNavigationSafety(currentHoverGrid.x, currentHoverGrid.y, sizeX, sizeY))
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
            if(obj is KitchenWorkSurface surface&&surface.HasMounted){UI.FloatingTextManager.Instance?.ShowWarning("Retira primero los aparatos del mesón",obj.transform.position+Vector3.up);return;}

            var appliance = obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>();
            if ((appliance != null && appliance.BlocksBuilding) ||
                obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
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

            obj.SurfaceHost?.Detach(obj);
            activeFurniture.Remove(obj);
            obj.UnregisterFromGrid();
            GameEvents.TriggerFurnitureSold(obj.furnitureData);
            DestroyBuildObject(obj.gameObject);
        }

        public bool StoreObject(GridObject obj)
        {
            if (obj == null || obj.furnitureData == null) return false;
            if (obj is KitchenWorkSurface surface && surface.HasMounted)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("Retira primero los aparatos del mesón", obj.transform.position + Vector3.up);
                return false;
            }

            var appliance = obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>();
            if ((appliance != null && appliance.BlocksBuilding) ||
                obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("Termina la cocina y despeja el mesón antes de almacenar.", obj.transform.position + Vector3.up);
                return false;
            }

            // No permitir almacenar mesas o sillas ocupadas
            if (obj is VillaDelChef.Restaurant.Table table && (table.tableState != VillaDelChef.Restaurant.TableState.Available && table.tableState != VillaDelChef.Restaurant.TableState.Dirty))
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("No puedes almacenar una mesa ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return false;
            }
            if (obj is VillaDelChef.Restaurant.Chair chair && chair.isOccupied)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowWarning("No puedes almacenar una silla ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return false;
            }

            // Desvincular sillas antes de almacenar la mesa
            if (obj is VillaDelChef.Restaurant.Table tbl)
            {
                tbl.UnlinkAllChairs();
            }
            else if (obj is VillaDelChef.Restaurant.Chair chr && chr.attachedTable != null)
            {
                chr.attachedTable.UnregisterChair(chr);
            }

            string furnID = obj.furnitureData.furnitureID;
            obj.SurfaceHost?.Detach(obj);
            activeFurniture.Remove(obj);
            obj.UnregisterFromGrid();

            // Guardar en el almacén persistente (pendingFurnitureToPlace)
            var list = ResolvePendingList();
            if (list != null)
            {
                list.Add(furnID);
                Save.SaveManager.Instance?.MarkDirty();
            }

            Vector3 worldPos = obj.transform.position;
            if (movingObject == obj)
            {
                movingObject = null;
                selectedFurniture = null;
                if (ghostPreviewInstance != null)
                {
                    DestroyBuildObject(ghostPreviewInstance);
                    ghostPreviewInstance = null;
                }
            }

            DestroyBuildObject(obj.gameObject);

            VillaDelChef.UI.FloatingTextManager.Instance?.Show("📦 ¡Guardado en Almacén!", worldPos + Vector3.up * 0.8f, new Color(0.3f, 0.95f, 0.95f));
            VillaDelChef.Managers.AudioManager.Instance?.PlayCoin();

            if (VillaDelChef.UI.BuildUI.Instance != null)
            {
                VillaDelChef.UI.BuildUI.Instance.PopulateCatalog();
            }

            return true;
        }

        public bool StoreCurrentMovingObject()
        {
            if (movingObject != null)
            {
                return StoreObject(movingObject);
            }
            return false;
        }

        public void SellCurrentMovingObject()
        {
            if (movingObject != null)
            {
                var target = movingObject;
                movingObject = null;
                selectedFurniture = null;
                if (ghostPreviewInstance != null)
                {
                    DestroyBuildObject(ghostPreviewInstance);
                    ghostPreviewInstance = null;
                }
                SellObject(target);
            }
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
                DestroyBuildObject(ghostPreviewInstance);
                ghostPreviewInstance = null;
            }
        }

        private static void DestroyBuildObject(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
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
            if(KitchenModuleRules.IsCountertop(data)&&(data.spriteFront==null||data.spriteBack==null||data.spriteSideRight==null))
            {Debug.LogError("El aparato necesita frente, espalda y perfil antes de colocarlo: "+data.furnitureID);return null;}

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
            if(data.workSurfaceSlots>0||!string.IsNullOrEmpty(data.kitchenUtility))
            {
                if(baseGrid!=null&&baseGrid.GetType()==typeof(GridObject))DestroyImmediate(baseGrid);
                var wsCol = GetOrAddComponent<BoxCollider2D>(obj);
                wsCol.isTrigger=false;
                wsCol.size = new Vector2(data.sizeX > 1 ? 1.5f : 0.8f, 0.8f);
                wsCol.offset = new Vector2(0f, -0.3f);
                return data.workSurfaceSlots>0?(GridObject)GetOrAddComponent<KitchenWorkSurface>(obj):GetOrAddComponent<KitchenUtilityStation>(obj);
            }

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
                    craftCol.size = new Vector2(data.sizeX > 1 ? 1.5f : 0.8f, 0.8f);
                    craftCol.offset = new Vector2(0f, -0.3f);
                    var craftStation = GetOrAddComponent<VillaDelChef.Crafting.CraftingStation>(obj);
                    craftStation.stationName = data.furnitureName;
                    craftStation.stationRenderer = obj.GetComponentInChildren<SpriteRenderer>();

                    string cid = data.furnitureID.ToLowerInvariant();
                    if(data.useExplicitCraftStation) craftStation.stationType=data.craftStationType;
                    else if(cid.Contains("batidora")||cid.Contains("mixer")) craftStation.stationType=CraftingStationType.Batidora;
                    else if(cid.Contains("juguera")||cid.Contains("licuadora")||cid.Contains("juicer")||cid.Contains("blender")) craftStation.stationType=CraftingStationType.Juguera;
                    else if(cid.Contains("fregadero")||cid.Contains("lavado")) craftStation.stationType=CraftingStationType.FregaderoLavado;
                    else if(cid.Contains("congelador")) craftStation.stationType=CraftingStationType.CongeladorPreservacion;
                    else if (cid == "station_molino" || cid.Contains("molino") || cid.Contains("mill")) craftStation.stationType = CraftingStationType.Molino;
                    else if (cid == "station_mesaamasado" || cid.Contains("amasado") || cid.Contains("dough")) craftStation.stationType = CraftingStationType.MesaAmasado;
                    else if (cid == "station_procesador" || cid.Contains("procesador") || cid.Contains("processor")) craftStation.stationType = CraftingStationType.Procesador;
                    else if (cid == "station_prensalactea" || cid.Contains("prensa") || cid.Contains("lactea") || cid.Contains("cheese")) craftStation.stationType = CraftingStationType.PrensaLactea;
                    else if (cid == "station_marmitadulce" || cid.Contains("marmita") || cid.Contains("dulce") || cid.Contains("pot")) craftStation.stationType = CraftingStationType.MarmitaDulce;
                    else
                    {
                        Debug.LogError("Estación de elaboración sin tipo explícito: "+data.furnitureID);
                        Destroy(obj);return null;
                    }

                    // CraftingStation.Start registers after GridObject.Initialize assigns its saved position.
                    gridObj = craftStation;
                    break;

                case FurnitureCategory.Cocina:
                    var sCol = GetOrAddComponent<BoxCollider2D>(obj);
                    sCol.isTrigger = false;
                    sCol.size = new Vector2(data.sizeX > 1 ? 1.5f : 0.8f, 0.8f);
                    sCol.offset = new Vector2(0f, -0.3f);

                    string fid = data.furnitureID.ToLowerInvariant();
                    if(data.useExplicitCraftStation||fid.Contains("batidora")||fid.Contains("mixer")||fid.Contains("juguera")||fid.Contains("licuadora")||fid.Contains("blender")||fid.Contains("juicer"))
                    {
                        var appliance=GetOrAddComponent<VillaDelChef.Crafting.CraftingStation>(obj);
                        appliance.stationName=data.furnitureName;appliance.stationRenderer=obj.GetComponentInChildren<SpriteRenderer>();
                        appliance.stationType=data.useExplicitCraftStation?data.craftStationType:fid.Contains("batidora")||fid.Contains("mixer")?CraftingStationType.Batidora:CraftingStationType.Juguera;
                        gridObj=appliance;
                    }
                    else if (fid == "station_microondas" || fid.Contains("microondas"))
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
                        if(data.useExplicitCookingStation)
                        {
                            station.stationType=data.cookingStationType;
                            station.stationData=System.Array.Find(Resources.LoadAll<StationSO>("Stations"),s=>s.stationType==data.cookingStationType);
                        }
                        else if(fid.Contains("preparacion"))station.stationType=StationType.MesaPreparacion;
                        else if (fid == "station_parrilla" || fid == "grill_01" || fid.Contains("parrilla") || fid.Contains("grill"))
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
                        if (KitchenModuleRules.IsDoor(data))
                        {
                            col.isTrigger = true;
                            gridObj.blocksWalkability = false;
                            var doorCtrl = GetOrAddComponent<VillaDelChef.Restaurant.DoorController>(obj);
                            doorCtrl.spriteClosed = data.spriteFront ?? data.shopIcon;
                            doorCtrl.spriteOpen = ResolveOpenSpriteForDoor(data);
                        }
                        else
                        {
                            col.isTrigger = false;
                        }
                    }
                    break;
            }

            return gridObj;
        }

        private Sprite ResolveOpenSpriteForDoor(FurnitureSO data)
        {
            if (data == null) return null;
            string id = (data.furnitureID ?? "").ToLowerInvariant();
            string openName = "door_restaurant_double_open";
            if (id.Contains("bistro")) openName = "door_kitchen_bistro_open";
            else if (id.Contains("rustic")) openName = "door_kitchen_rustic_open";
            else if (id.Contains("steel")) openName = "door_kitchen_steel_open";
            else if (id.Contains("kitchen") || id.Contains("wood")) openName = "door_kitchen_open";

            Sprite sp = Resources.Load<Sprite>($"Decorations/{openName}") ?? Resources.Load<Sprite>(openName);
#if UNITY_EDITOR
            if (sp == null)
            {
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Construction/Doors/{openName}.png")
                     ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Environment/Decorations/{openName}.png");
            }
#endif
            return sp;
        }

        /// <summary>
        /// F04: Captura el mobiliario activo para persistencia en SaveData.
        /// </summary>
        public void PopulateSaveData(SaveData data)
        {
            if (data == null) return;
            // Never capture scene furniture before the one-time layout decision.
            if (!furnitureLayoutInitialized) return;
            if (data.placedFurniture == null)
            {
                data.placedFurniture = new List<PlacedFurnitureData>();
            }
            data.placedFurniture.Clear();

            var serializedObjects = new HashSet<GridObject>();
            var serializedInstanceIDs = new HashSet<string>();
            foreach (var item in activeFurniture)
            {
                if (item == null || item.IsBeingDestroyed || !item.gameObject.activeInHierarchy) continue;
                // RestaurantBootstrap and restore paths can discover the same component.
                // A repeated reference must never become a second saved piece of furniture.
                if (!serializedObjects.Add(item)) continue;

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
                    else if (!serializedInstanceIDs.Add(item.instanceID))
                    {
                        // Two different live objects inherited the same legacy identity.
                        // Keep both physical objects, but repair the second identity before save.
                        item.instanceID = System.Guid.NewGuid().ToString("N");
                    }
                    serializedInstanceIDs.Add(item.instanceID);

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
                        surfaceHostID = item.SurfaceHost!=null?item.SurfaceHost.instanceID:"",
                        surfaceSlot = item.SurfaceSlot,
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
                    case CraftingStationType.Batidora:return Resources.Load<FurnitureSO>("Furniture/station_batidora");
                    case CraftingStationType.Juguera:return Resources.Load<FurnitureSO>("Furniture/station_juguera");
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
        /// snapshot incompleto y layout vacío intencionalmente.
        /// </summary>
        public void RestoreFromSave(SaveData data)
        {
            if (data == null) return;

            // Restoring a snapshot (or adopting a legacy world) is itself the one-time
            // layout decision. Without this flag, PopulateSaveData() refuses to serialize
            // the restored furniture and a second save silently empties the layout (R04).
            furnitureLayoutInitialized = true;

            if (!data.hasSavedFurnitureLayout)
            {
                // No snapshot: this is a legacy/adoption path. Never run the organizer.
                EnsureSceneFurnitureRegistered(true);
                VillaDelChef.Restaurant.Table.RestoreAllTablesFromSave(data);
                VillaDelChef.Restaurant.FurnitureSocketHost.RestoreAllSurfaceSlotsFromSave(data);
                return;
            }

            if (data.placedFurniture == null) data.placedFurniture = new List<PlacedFurnitureData>();

            int originalEntryCount = data.placedFurniture.Count;
            data.placedFurniture = SanitizeFurnitureSnapshot(data.placedFurniture);
            if (data.placedFurniture.Count != originalEntryCount)
            {
                Debug.LogWarning($"[BuildManager] Se eliminaron {originalEntryCount - data.placedFurniture.Count} entradas duplicadas del snapshot de muebles.");
                SaveManager.Instance?.MarkDirty();
            }

            if (data.placedFurniture.Count == 0)
            {
                // Snapshot válido pero intencionalmente vacío: respetar la decisión del jugador.
                DestroyActiveFurnitureForRestore();
                data.starterLayoutInitialized = true;
                return;
            }

            // 3. Pre-validar si los muebles del snapshot se pueden resolver antes de destruir la escena
            List<System.Tuple<PlacedFurnitureData, FurnitureSO>> toReconstruct = new List<System.Tuple<PlacedFurnitureData, FurnitureSO>>();
            List<string> unresolved = new List<string>();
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
                else
                {
                    unresolved.Add(entry.furnitureID + "@" + entry.gridX + "," + entry.gridY);
                }
            }

            // Snapshot incompleto: si algún mueble no se puede resolver, no destruir el mundo actual para prevenir pérdida
            if (toReconstruct.Count < data.placedFurniture.Count)
            {
                Debug.LogWarning($"[BuildManager] Snapshot incompleto ({toReconstruct.Count}/{data.placedFurniture.Count} muebles resueltos). " +
                                 $"No se modificó el layout. Diagnóstico: {string.Join(", ", unresolved)}. " +
                                 "Para reparar con backup y confirmación, usa Tools > Villa del Chef > QA > Diagnose and Repair Invalid Saved Furniture.");
                return;
            }

            DestroyActiveFurnitureForRestore();

            toReconstruct.Sort((a,b)=>(a.Item2.workSurfaceSlots>0?0:1).CompareTo(b.Item2.workSurfaceSlots>0?0:1));
            BindLegacyJobs(data);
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
                    gridObj.AwaitingSurface=KitchenModuleRules.IsCountertop(furnSO);
                    gridObj.Setup(furnSO, new Vector2Int(entry.gridX, entry.gridY), entry.rotationDegrees);
                    if(gridObj.AwaitingSurface)
                    {
                        var host=activeFurniture.Find(o=>o is KitchenWorkSurface&&o.instanceID==entry.surfaceHostID) as KitchenWorkSurface;
                        if(host==null||!host.Mount(gridObj,entry.surfaceSlot))EnsureCountertopSupport(gridObj);
                    }

                    if (gridObj is VillaDelChef.Restaurant.Table table && entry.isDirty)
                    {
                        table.MarkDirty();
                    }
                }
            }

            EnsureAllCountertopSupports();
            // Auto-vincular sillas y mesas reconstruidas
            foreach (var obj in activeFurniture)
            {
                if (obj is VillaDelChef.Restaurant.Table table)
                {
                    table.AutoDetectAdjacentChairs();
                }
            }
            data.starterLayoutInitialized = true;
            furnitureLayoutInitialized = true;
            VillaDelChef.Restaurant.Table.RestoreAllTablesFromSave(data);
            VillaDelChef.Restaurant.FurnitureSocketHost.RestoreAllSurfaceSlotsFromSave(data);
        }

        private void DestroyActiveFurnitureForRestore()
        {
            // No confiar exclusivamente en activeFurniture: una escena antigua puede contener
            // una mesa huérfana todavía visible que el bootstrap no alcanzó a registrar.
            var restoreTargets = new HashSet<GridObject>(activeFurniture.Where(obj => obj != null));
            foreach (GridObject sceneObject in Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude))
                if (sceneObject != null) restoreTargets.Add(sceneObject);

            foreach (GridObject obj in restoreTargets)
            {
                if (obj != null && obj.playerMovable)
                {
                    obj.UnregisterFromGrid();
                    // Destroy is deferred in Play; deactivate now so singletons/occupancy release immediately.
                    obj.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(obj.gameObject);
                    else DestroyImmediate(obj.gameObject);
                }
            }
            activeFurniture.Clear();
        }

        /// <summary>
        /// Elimina sólo duplicados inequívocos. Se prioriza instanceID; para saves antiguos
        /// sin identidad se usa mueble+celda+rotación y, en aparatos de mesón, host+slot.
        /// Conserva el orden para que la reconstrucción siga siendo determinista.
        /// </summary>
        public static List<PlacedFurnitureData> SanitizeFurnitureSnapshot(IEnumerable<PlacedFurnitureData> source)
        {
            var result = new List<PlacedFurnitureData>();
            if (source == null) return result;

            var instanceIDs = new HashSet<string>();
            var legacyPlacements = new HashSet<string>();
            foreach (PlacedFurnitureData entry in source)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.furnitureID)) continue;

                if (!string.IsNullOrWhiteSpace(entry.instanceID))
                {
                    if (!instanceIDs.Add(entry.instanceID)) continue;
                }
                else
                {
                    string surfaceKey = string.IsNullOrWhiteSpace(entry.surfaceHostID)
                        ? "world"
                        : entry.surfaceHostID + ":" + entry.surfaceSlot;
                    string placementKey = entry.furnitureID + "@" + entry.gridX + "," + entry.gridY +
                                          ":" + entry.rotationDegrees + ":" + surfaceKey;
                    if (!legacyPlacements.Add(placementKey)) continue;
                }

                result.Add(entry);
            }
            return result;
        }

        private bool CountertopTarget(Vector2Int pos,out KitchenWorkSurface host,out int slot,out Vector2Int size)
        {
            var grid=GridManager.Instance;host=KitchenWorkSurface.FindAt(activeFurniture,pos,movingObject,out slot);
            var support=Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
            size=support!=null?new Vector2Int(currentRotation%180==0?support.GridWidth:support.GridDepth,currentRotation%180==0?support.GridDepth:support.GridWidth):Vector2Int.one;
            if(grid==null)return false;
            if(host!=null)return grid.IsAreaUnlocked(host.gridPosition.x,host.gridPosition.y,host.CurrentSizeX,host.CurrentSizeY)&&grid.IsAreaInAllowedZones(host.gridPosition.x,host.gridPosition.y,host.CurrentSizeX,host.CurrentSizeY,selectedFurniture.allowedZones);
            return support!=null&&grid.IsAreaAvailable(pos.x,pos.y,size.x,size.y,movingObject)&&grid.IsAreaUnlocked(pos.x,pos.y,size.x,size.y)&&grid.IsAreaInAllowedZones(pos.x,pos.y,size.x,size.y,selectedFurniture.allowedZones)&&grid.IsAreaInAllowedZones(pos.x,pos.y,size.x,size.y,support.allowedZones)&&ValidateNavigationSafety(pos.x,pos.y,size.x,size.y);
        }
        private KitchenWorkSurface CreateSupport(Vector2Int pos,int rotation)
        {
            var support=Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");if(support==null)return null;
            var host=CreateFunctionalFurniture(support) as KitchenWorkSurface;if(host==null)return null;
            host.instanceID=System.Guid.NewGuid().ToString("N");activeFurniture.Add(host);host.Setup(support,pos,rotation);return host;
        }
        private bool TryPlaceCountertop()
        {
            if(!CountertopTarget(currentHoverGrid,out var host,out int slot,out _))return false;
            bool pending=movingObject==null&&HasPendingFurniture(selectedFurniture.furnitureID),purchase=movingObject==null&&!pending;
            if(purchase)
            {
                int level=Progression.ProgressionManager.Instance!=null?Progression.ProgressionManager.Instance.CurrentLevel:1;
                if(level<selectedFurniture.unlockLevel||EconomyManager.Instance==null||!EconomyManager.Instance.SpendCoins(selectedFurniture.cost))return false;
            }
            var item=movingObject!=null?movingObject:CreateFunctionalFurniture(selectedFurniture);
            if(item==null){if(purchase)EconomyManager.Instance.AddCoins(selectedFurniture.cost);return false;}
            if(host==null){host=CreateSupport(currentHoverGrid,currentRotation);slot=0;}
            if(host==null){if(purchase)EconomyManager.Instance.AddCoins(selectedFurniture.cost);if(movingObject==null)Destroy(item.gameObject);return false;}
            if(!activeFurniture.Contains(item))activeFurniture.Add(item);
            item.UnregisterFromGrid();item.SurfaceHost?.Detach(item);item.AwaitingSurface=true;item.gameObject.SetActive(true);
            if(string.IsNullOrEmpty(item.instanceID))item.instanceID=System.Guid.NewGuid().ToString("N");
            item.Setup(selectedFurniture,host.gridPosition,currentRotation);
            if(!host.Mount(item,slot))throw new System.InvalidOperationException("La plaza validada cambió durante la colocación");
            movingObject=null;if(pending)ConsumePendingFurniture(selectedFurniture.furnitureID);
            SaveManager.Instance?.MarkDirty();GameEvents.TriggerFurniturePlaced(selectedFurniture,host.gridPosition);
            GameEvents.TriggerQuestProgressMade(QuestType.BuyFurniture,selectedFurniture.furnitureID,1);
            CancelSelection();UI.BuildUI.Instance?.PopulateCatalog();return true;
        }
        // One-time recovery for old floor-standing microwaves and V3 countertop devices.
        // Bind their jobs to persistent instance IDs BEFORE changing coordinates.
        private void BindLegacyJobs(SaveData data)
        {
            if(data?.placedFurniture==null)return;
            foreach(var entry in data.placedFurniture)
            {
                if(string.IsNullOrEmpty(entry.instanceID))entry.instanceID=System.Guid.NewGuid().ToString("N");
                if(data.applianceJobs!=null)foreach(var job in data.applianceJobs)if(string.IsNullOrEmpty(job.instanceID)&&job.gridX==entry.gridX&&job.gridY==entry.gridY)job.instanceID=entry.instanceID;
                if(data.craftingStations!=null)foreach(var job in data.craftingStations)if(string.IsNullOrEmpty(job.instanceID)&&job.gridX==entry.gridX&&job.gridY==entry.gridY)job.instanceID=entry.instanceID;
                if(data.activeCookingStations!=null)foreach(var job in data.activeCookingStations)if(string.IsNullOrEmpty(job.instanceID)&&job.gridX==entry.gridX&&job.gridY==entry.gridY)job.instanceID=entry.instanceID;
            }
        }
        public bool EnsureCountertopSupport(GridObject item)
        {
            if(item==null||item.SurfaceHost!=null||!KitchenModuleRules.IsCountertop(item.furnitureData))return true;
            var grid=GridManager.Instance;if(grid==null)return false;
            var host=KitchenWorkSurface.FindAt(activeFurniture,item.gridPosition,item,out int slot);
            if(host!=null)return host.Mount(item,slot);
            // Prefer an existing worktop elsewhere before buying another included base.
            foreach(var obj in activeFurniture)if(obj is KitchenWorkSurface existing&&existing.FreeSlot(item,out slot))return existing.Mount(item,slot);
            var support=Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");if(support==null)return false;
            var origin=item.gridPosition;
            for(int radius=0;radius<grid.gridWidth+grid.gridHeight;radius++)
            for(int y=0;y<grid.gridHeight;y++)for(int x=0;x<grid.gridWidth;x++)
            {
                if(Mathf.Abs(x-origin.x)+Mathf.Abs(y-origin.y)!=radius)continue;
                if(!grid.IsAreaAvailable(x,y,support.GridWidth,support.GridDepth,item)||!grid.IsAreaUnlocked(x,y,support.GridWidth,support.GridDepth)||!grid.IsAreaInAllowedZones(x,y,support.GridWidth,support.GridDepth,item.furnitureData.allowedZones)||!grid.IsAreaInAllowedZones(x,y,support.GridWidth,support.GridDepth,support.allowedZones)||!ValidateNavigationSafety(x,y,support.GridWidth,support.GridDepth))continue;
                item.UnregisterFromGrid();item.AwaitingSurface=true;
                host=CreateSupport(new Vector2Int(x,y),0);return host!=null&&host.Mount(item,0);
            }
            Debug.LogWarning("No hay lugar para un mesón de "+item.name+". Despeja espacio; no se eliminó el aparato.");
            item.UnregisterFromGrid();item.AwaitingSurface=true;return false;
        }
        public void EnsureAllCountertopSupports()
        {
            foreach(var item in new List<GridObject>(activeFurniture))EnsureCountertopSupport(item);
        }
        public void EnsureSceneFurnitureRegistered(bool applyGridPositions = true)
        {
            BindLegacyJobs(SaveManager.Instance?.CurrentSave);
            if (activeFurniture == null) activeFurniture = new List<GridObject>();
            var sceneObjects = Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude);
            foreach (var obj in sceneObjects)
            {
                if (obj == null || obj.IsBeingDestroyed) continue;
                if (obj.furnitureData == null)
                {
                    obj.furnitureData = ResolveMissingFurnitureData(obj);
                }

                if (applyGridPositions)
                {
                    // Legacy adoption: the grid fields are the last state the player saw.
                    obj.UnregisterFromGrid();
                    obj.UpdateWorldPosition();
                    obj.ApplyRotationVisuals(obj.rotationDegrees);
                }

                obj.RegisterWithGrid();
                KitchenFurniturePresentation.Ensure(obj);
                if (!activeFurniture.Contains(obj)) activeFurniture.Add(obj);
            }
        }

        /// <summary>
        /// Compatibilidad: antes se llamaba desde RestaurantBootstrap. Ahora el dueño
        /// único de la decisión es InitializeFurnitureLayout(), ejecutado una sola vez.
        /// </summary>
        public void EnsureStarterRestaurantSetup()
        {
            if (!furnitureLayoutInitialized) InitializeFurnitureLayout();
            else EnsureAllCountertopSupports();
        }

        /// <summary>
        /// Construye la cocina inicial reutilizando los módulos funcionales de la escena
        /// que ya tienen arte y componentes, y elimina duplicados/equipo avanzado.
        /// Solo se ejecuta en una partida nueva.
        /// </summary>
        private void ApplyStarterKitchenLayout()
        {
            if (GridManager.Instance == null)
            {
                Debug.LogError("[BuildManager] No hay GridManager: no se puede crear la cocina inicial.");
                return;
            }

            EnsureSceneFurnitureRegistered(false);

            var all = Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude).ToList();
            foreach (var item in activeFurniture)
                if (item != null && !all.Contains(item)) all.Add(item);

            var kitchenObjects = all
                .Where(o => o != null && !o.IsBeingDestroyed && IsInsideStarterKitchen(o) && IsKitchenEquipmentCandidate(o))
                .ToList();

            var sink = kitchenObjects.OfType<VillaDelChef.Preservation.WashStation>().FirstOrDefault();
            var fridge = kitchenObjects.OfType<VillaDelChef.Preservation.ColdStorageStation>().FirstOrDefault(IsRefrigerator);
            var stove = kitchenObjects.OfType<VillaDelChef.Cooking.CookingStation>().FirstOrDefault(s => s.stationType == StationType.Cocina);
            var oven = kitchenObjects.OfType<VillaDelChef.Cooking.CookingStation>().FirstOrDefault(s => s.stationType == StationType.Horno);
            var grill = kitchenObjects.OfType<VillaDelChef.Cooking.CookingStation>().FirstOrDefault(s => s.stationType == StationType.Parrilla);
            var counter = Object.FindAnyObjectByType<VillaDelChef.Restaurant.DeliveryCounter>();
            var mill = all.OfType<VillaDelChef.Crafting.CraftingStation>().FirstOrDefault(s => s.stationType == CraftingStationType.Molino);
            var proc = all.OfType<VillaDelChef.Crafting.CraftingStation>().FirstOrDefault(s => s.stationType == CraftingStationType.Procesador);
            var dough = all.OfType<VillaDelChef.Crafting.CraftingStation>().FirstOrDefault(s => s.stationType == CraftingStationType.MesaAmasado);

            var keep = new HashSet<GridObject>();
            if (sink != null) keep.Add(sink);
            if (fridge != null) keep.Add(fridge);
            if (stove != null) keep.Add(stove);
            if (oven != null) keep.Add(oven);
            if (grill != null) keep.Add(grill);
            if (counter != null) keep.Add(counter);
            if (mill != null) keep.Add(mill);
            if (proc != null) keep.Add(proc);
            if (dough != null) keep.Add(dough);

            foreach (var obj in kitchenObjects)
            {
                if (!keep.Contains(obj)) RemoveLayoutObject(obj);
            }

            // Solo puede existir un mostrador de pase activo y una sola instancia de cada estación crafting básica.
            foreach (var otherCounter in Object.FindObjectsByType<VillaDelChef.Restaurant.DeliveryCounter>(FindObjectsInactive.Exclude))
            {
                if (otherCounter != null && otherCounter != counter) RemoveLayoutObject(otherCounter);
            }
            foreach (var otherCraft in all.OfType<VillaDelChef.Crafting.CraftingStation>().ToList())
            {
                if (otherCraft.SurfaceHost == null && !keep.Contains(otherCraft)) RemoveLayoutObject(otherCraft);
            }

            // --- ZONA DE COCCIÓN (Pared Sur, y = 1, x: 8..17) ---
            PlaceStarterObject(stove, "stove_01", new Vector2Int(9, 1), 0);
            PlaceStarterObject(null, "station_freidora", new Vector2Int(11, 1), 0);
            PlaceStarterObject(grill, "grill_01", new Vector2Int(12, 1), 0);
            PlaceStarterObject(null, "station_horno_industrial", new Vector2Int(15, 1), 0);
            PlaceStarterObject(oven, "station_horno", new Vector2Int(17, 1), 0);

            // --- ZONA DE EMPLATADO / DESPACHO (Pared Sur, y = 1, x: 18..23) ---
            PlaceStarterObject(counter, "counter_delivery", new Vector2Int(20, 1), 0);

            // --- ZONA DE LAVADO (Pared Norte, y = 5, x: 8..12) ---
            PlaceStarterObject(sink, "station_fregadero", new Vector2Int(9, 5), 0);
            PlaceStarterObject(proc, "station_procesador", new Vector2Int(11, 5), 0);

            // --- ZONA DE PREPARACIÓN (Pared Norte, y = 5, x: 14..18) ---
            PlaceStarterObject(dough, "station_mesaamasado", new Vector2Int(14, 5), 0);
            PlaceStarterObject(null, "kitchen_worktop", new Vector2Int(16, 5), 0);

            // --- ZONA DE ALMACENAMIENTO (Pared Norte, y = 5, x: 19..23) ---
            PlaceStarterObject(null, "station_congelador", new Vector2Int(18, 5), 0);
            PlaceStarterObject(fridge, "station_refrigerador", new Vector2Int(19, 5), 0);
            PlaceStarterObject(mill, "station_molino", new Vector2Int(21, 5), 0);
            PlaceStarterObject(null, "station_microondas", new Vector2Int(22, 5), 0);

            foreach (var obj in activeFurniture)
                if (obj != null) KitchenFurniturePresentation.Ensure(obj);
        }

        private static bool IsRefrigerator(VillaDelChef.Preservation.ColdStorageStation cold)
        {
            if (cold == null) return false;
            string name = cold.name.ToLowerInvariant();
            if (name.Contains("congelador") || name.Contains("freezer")) return false;
            if (cold.stationData != null && cold.stationData.stationType == StationType.Congelador) return false;
            return true;
        }

        private static bool IsInsideStarterKitchen(GridObject obj)
        {
            var grid = GridManager.Instance;
            if (grid == null || obj == null) return false;
            if (grid.IsInsideKitchen(obj.gridPosition)) return true;
            Vector2Int center = grid.WorldToGrid(obj.transform.position);
            int sizeX = Mathf.Max(1, obj.CurrentSizeX);
            int sizeY = Mathf.Max(1, obj.CurrentSizeY);
            Vector2Int origin = new Vector2Int(center.x - sizeX / 2, center.y - sizeY / 2);
            for (int x = origin.x; x < origin.x + sizeX; x++)
                for (int y = origin.y; y < origin.y + sizeY; y++)
                    if (grid.IsInsideKitchen(x, y)) return true;
            return false;
        }

        private static bool IsKitchenEquipmentCandidate(GridObject obj)
        {
            return obj is VillaDelChef.Cooking.CookingStation
                || obj is VillaDelChef.Preservation.WashStation
                || obj is VillaDelChef.Preservation.ColdStorageStation
                || obj is VillaDelChef.Cooking.MicrowaveStation
                || obj is VillaDelChef.Crafting.CraftingStation
                || obj is KitchenWorkSurface
                || obj is KitchenUtilityStation
                || obj is VillaDelChef.Restaurant.DeliveryCounter;
        }

        private void RemoveLayoutObject(GridObject obj)
        {
            if (obj == null) return;
            activeFurniture.Remove(obj);
            obj.UnregisterFromGrid();
            obj.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(obj.gameObject);
            else DestroyImmediate(obj.gameObject);
        }

        private GridObject PlaceStarterObject(GridObject obj, string fallbackFurnitureID, Vector2Int position, int rotation)
        {
            var fallback = Resources.Load<FurnitureSO>("Furniture/" + fallbackFurnitureID);
            if (obj == null)
            {
                if (fallback == null) { Debug.LogError("[BuildManager] Falta el recurso de cocina: " + fallbackFurnitureID); return null; }
                obj = CreateFunctionalFurniture(fallback);
                if (obj == null) return null;
                obj.instanceID = System.Guid.NewGuid().ToString("N");
                activeFurniture.Add(obj);
            }
            else
            {
                obj.UnregisterFromGrid();
                if (fallback != null) obj.furnitureData = fallback;
                if (!activeFurniture.Contains(obj)) activeFurniture.Add(obj);
            }

            if (obj.furnitureData == null) obj.furnitureData = fallback;
            if (obj.furnitureData == null) return null;

            obj.overrideSizeX = 0;
            obj.overrideSizeY = 0;
            obj.blocksWalkability = true;
            obj.Setup(obj.furnitureData, position, rotation);
            return obj;
        }

        private KitchenWorkSurface CreateStarterWorktop(Vector2Int position, string[] applianceIDs)
        {
            var worktopSO = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
            if (worktopSO == null) { Debug.LogError("[BuildManager] Falta kitchen_worktop."); return null; }
            var host = CreateFunctionalFurniture(worktopSO) as KitchenWorkSurface;
            if (host == null) return null;

            host.instanceID = System.Guid.NewGuid().ToString("N");
            host.gameObject.name = "Meson_" + position.x + "_" + position.y;
            activeFurniture.Add(host);
            host.Setup(worktopSO, position, 0);

            if (applianceIDs != null)
            {
                int slot = 0;
                foreach (string applianceID in applianceIDs)
                {
                    var applianceSO = Resources.Load<FurnitureSO>("Furniture/" + applianceID);
                    if (applianceSO == null) continue;
                    var appliance = CreateFunctionalFurniture(applianceSO);
                    if (appliance == null) continue;
                    appliance.instanceID = System.Guid.NewGuid().ToString("N");
                    appliance.gameObject.name = applianceSO.furnitureName;
                    activeFurniture.Add(appliance);
                    appliance.AwaitingSurface = true;
                    appliance.Setup(applianceSO, host.gridPosition, 0);
                    if (!host.Mount(appliance, slot))
                    {
                        RemoveLayoutObject(appliance);
                    }
                    slot++;
                }
            }
            return host;
        }

        private void EnsureStarterDiningSet()
        {
            if (activeFurniture.Exists(f => f is VillaDelChef.Restaurant.Table)) return;

            var tableSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
            var chairSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            if (tableSO == null || chairSO == null) return;

            Vector2Int[] tablePositions =
            {
                new Vector2Int(10, 8),
                new Vector2Int(18, 8),
                new Vector2Int(10, 12),
                new Vector2Int(18, 12)
            };

            for (int i = 0; i < tablePositions.Length; i++)
            {
                var pos = tablePositions[i];
                var table = CreateFunctionalFurniture(tableSO);
                if (table != null)
                {
                    table.gameObject.name = $"Table_{pos.x}_{pos.y}";
                    activeFurniture.Add(table);
                    table.Setup(tableSO, pos, 0);
                    var sr = table.GetComponent<SpriteRenderer>();
                    if (sr != null && tableSO.shopIcon != null) sr.sprite = tableSO.shopIcon;
                }

                var left = CreateFunctionalFurniture(chairSO);
                if (left != null) { activeFurniture.Add(left); left.Setup(chairSO, new Vector2Int(pos.x - 1, pos.y), 90); }
                var right = CreateFunctionalFurniture(chairSO);
                if (right != null) { activeFurniture.Add(right); right.Setup(chairSO, new Vector2Int(pos.x + 2, pos.y), 270); }
            }
        }

        private void MovePlayerToStarterSpawn()
        {
            var grid = GridManager.Instance;
            if (grid == null) return;
            GameObject player = GameObject.Find("PlayerAvatar_Chef") ?? GameObject.Find("PlayerAvatar");
            if (player == null) return;
            Vector2Int cell = grid.WorldToGrid(player.transform.position);
            if (grid.IsInsideKitchen(cell.x, cell.y))
            {
                player.transform.position = KitchenLayoutPlan.PlayerSpawnWorld;
                Debug.Log("[BuildManager] Jugador reubicado al pasillo libre de la cocina inicial.");
            }
        }

        private void CreateOrUpdateGhost()
        {
            if (ghostPreviewInstance != null)
            {
                DestroyBuildObject(ghostPreviewInstance);
            }

            if (selectedFurniture == null) return;

            ghostPreviewInstance = new GameObject("GhostPreview");
            ghostPreviewInstance.transform.localScale = Vector3.one;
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
                ghostPreviewInstance.transform.rotation = Quaternion.identity;
            }
            ghostPreviewInstance.transform.localScale = Vector3.one;
            KitchenFurniturePresentation.EnsurePreview(ghostPreviewInstance,selectedFurniture,currentRotation);
        }

        private bool ValidateNavigationSafety(int startX, int startY, int sizeX, int sizeY)
        {
            if (GridManager.Instance == null) return true;
            if (BlocksRestrictedPassage(startX, startY, sizeX, sizeY)) return false;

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

                // 4. Kitchen: every functional station must remain reachable from the
                //    kitchen aisle, and kitchen equipment must expose a free perimeter.
                if (isSafe) isSafe = ValidateKitchenAccess(startX, startY, sizeX, sizeY);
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

        private bool IsFloorPlacementAreaValid(Vector2Int origin, int sizeX, int sizeY)
        {
            var grid = GridManager.Instance;
            if (grid == null) return false;

            for (int x = origin.x; x < origin.x + sizeX; x++)
            {
                for (int y = origin.y; y < origin.y + sizeY; y++)
                {
                    var cell = grid.GetCell(x, y);
                    if (cell == null || !cell.isUnlocked || cell.isStaticObstacle) return false;
                    if (cell.occupyingObject != null
                        && cell.occupyingObject.furnitureData != null
                        && cell.occupyingObject.furnitureData.category == FurnitureCategory.Pared)
                    {
                        return false;
                    }
                }
            }

            // One floor finish per cell: remove the old one before laying a different one.
            foreach (var obj in activeFurniture)
            {
                if (obj == null || obj == movingObject || obj.IsBeingDestroyed) continue;
                if (obj.furnitureData == null || obj.furnitureData.category != FurnitureCategory.Piso) continue;
                if (obj.gridPosition.x >= origin.x && obj.gridPosition.x < origin.x + sizeX &&
                    obj.gridPosition.y >= origin.y && obj.gridPosition.y < origin.y + sizeY)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// La cocina debe seguir siendo navegable y cada estación funcional debe conservar
        /// al menos una celda de acceso. Se evalúa con las celdas candidatas ya bloqueadas.
        /// </summary>
        private bool ValidateKitchenAccess(int startX, int startY, int sizeX, int sizeY)
        {
            var grid = GridManager.Instance;
            if (grid == null) return true;

            Vector2Int probe = FindKitchenProbeCell();
            if (probe.x < 0 || probe.y < 0) return false;

            bool candidateNeedsAccess = movingObject is VillaDelChef.Cooking.CookingStation
                || movingObject is VillaDelChef.Preservation.WashStation
                || movingObject is VillaDelChef.Preservation.ColdStorageStation
                || movingObject is VillaDelChef.Cooking.MicrowaveStation
                || movingObject is VillaDelChef.Crafting.CraftingStation
                || movingObject is KitchenWorkSurface
                || movingObject is VillaDelChef.Restaurant.DeliveryCounter;

            if (selectedFurniture != null)
            {
                candidateNeedsAccess |= selectedFurniture.category == FurnitureCategory.Cocina
                    || selectedFurniture.category == FurnitureCategory.EstacionCrafting
                    || selectedFurniture.category == FurnitureCategory.MesaEntrega
                    || selectedFurniture.workSurfaceSlots > 0;
            }

            if (candidateNeedsAccess && !HasReachablePerimeter(probe, startX, startY, sizeX, sizeY))
            {
                return false;
            }

            foreach (var obj in activeFurniture)
            {
                if (!IsKitchenFunctional(obj)) continue;
                if (Utilities.GridPathfinding.FindPath(probe, obj) == null) return false;
            }

            return true;
        }

        private static Vector2Int FindKitchenProbeCell()
        {
            var grid = GridManager.Instance;
            if (grid == null) return new Vector2Int(-1, -1);

            Vector2Int preferred = KitchenLayoutPlan.AisleProbe;
            if (grid.IsWalkable(preferred.x, preferred.y) &&
                grid.GetCell(preferred.x, preferred.y)?.occupyingObject == null)
            {
                return preferred;
            }

            RectInt bounds = grid.kitchenBounds;
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    if (grid.IsWalkable(x, y) && grid.GetCell(x, y)?.occupyingObject == null)
                        return new Vector2Int(x, y);
                }
            }
            return new Vector2Int(-1, -1);
        }

        private static bool HasReachablePerimeter(Vector2Int start, int x, int y, int sizeX, int sizeY)
        {
            var grid = GridManager.Instance;
            if (grid == null) return false;

            // Only orthogonal perimeter cells count as usable access.
            for (int cx = x; cx < x + sizeX; cx++)
            {
                if (IsFreeReachableCell(grid, start, cx, y - 1)) return true;
                if (IsFreeReachableCell(grid, start, cx, y + sizeY)) return true;
            }
            for (int cy = y; cy < y + sizeY; cy++)
            {
                if (IsFreeReachableCell(grid, start, x - 1, cy)) return true;
                if (IsFreeReachableCell(grid, start, x + sizeX, cy)) return true;
            }
            return false;
        }

        private static bool IsFreeReachableCell(GridManager grid, Vector2Int start, int x, int y)
        {
            if (!grid.IsInsideGrid(x, y) || !grid.IsWalkable(x, y)) return false;
            var cell = grid.GetCell(x, y);
            if (cell != null && cell.occupyingObject != null) return false;
            return Utilities.GridPathfinding.FindPath(start, new Vector2Int(x, y)) != null;
        }

        private static bool IsKitchenFunctional(GridObject obj)
        {
            if (obj == null || obj.IsBeingDestroyed || !obj.gameObject.activeInHierarchy) return false;
            if (obj.SurfaceHost != null) return false; // the worktop owns access
            if (obj is VillaDelChef.Restaurant.Table || obj is VillaDelChef.Restaurant.Chair) return false;
            if (!(obj is VillaDelChef.Cooking.CookingStation
                || obj is VillaDelChef.Preservation.WashStation
                || obj is VillaDelChef.Preservation.ColdStorageStation
                || obj is VillaDelChef.Cooking.MicrowaveStation
                || obj is VillaDelChef.Crafting.CraftingStation
                || obj is KitchenWorkSurface
                || obj is VillaDelChef.Restaurant.DeliveryCounter))
            {
                return false;
            }
            if (obj is VillaDelChef.Restaurant.DeliveryCounter) return true;
            return GridManager.Instance != null && GridManager.Instance.IsInsideKitchen(obj.gridPosition);
        }
    }
}

