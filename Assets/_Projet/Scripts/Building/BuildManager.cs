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
        private readonly List<VillaDelChef.Restaurant.Chair> movingTableOriginalChairs = new List<VillaDelChef.Restaurant.Chair>();

        private Vector2Int currentHoverGrid;
        private bool isCurrentPosValid = false;
        public bool IsCurrentPosValid => isCurrentPosValid;

        private bool furnitureLayoutInitialized = false;
        private bool snapshotCaptureBlocked;
        public bool FurnitureLayoutInitialized => furnitureLayoutInitialized;

        // Las tres bases de R15 son mesones individuales. La identidad de la instancia
        // conserva su tamaño al reconstruir sin modificar el catálogo ni SaveData.
        private const string CompactPrefix = "r15_1x1_";
        private VillaDelChef.Restaurant.KitchenSurfaceAnchor[] prepProps;

        private void RefreshKitchenJoins()
        {
            KitchenRunContinuity.InstallForModules(activeFurniture.ToArray());

            // Al restaurar se recrean los muebles, pero los adornos de escena sobreviven.
            // Resolver el KitchenVisual definitivo, nunca el mesón sur que comparte el SO.
            prepProps ??= Object.FindObjectsByType<VillaDelChef.Restaurant.KitchenSurfaceAnchor>(FindObjectsInactive.Include)
                .Where(a => a.gameObject.scene == gameObject.scene &&
                    (a.name == "Prop_Prep_IngredientContainers" || a.name == "Prop_Prep_StandMixer" ||
                     a.name == "Prop_Prep_CuttingBoard" || a.name == "Prop_Prep_ChefKnife")).ToArray();
            if (prepProps.Length == 0) return;
            GridObject FindFrontModule<T>(string id) where T : GridObject
            {
                var position = KitchenLayoutPlan.PositionOf(id);
                return activeFurniture.Find(o => o != null && o is T && o.gridPosition == position &&
                    o.rotationDegrees == 0 && o.CurrentSizeX == 2 &&
                    o.furnitureData != null && o.furnitureData.furnitureID == id &&
                    o.gameObject.activeInHierarchy && !o.IsBeingDestroyed);
            }
            var prep = FindFrontModule<KitchenWorkSurface>("kitchen_worktop");
            var dough = FindFrontModule<VillaDelChef.Crafting.CraftingStation>("station_mesaamasado");
            foreach (var anchor in prepProps)
            {
                if (anchor == null) continue;
                // Tabla y cuchillo antiguos conservan el anclaje, pero el arte ya los incluye.
                bool legacy = KitchenFurniturePresentation.IsLegacyUtensil(anchor.name);
                var module = legacy ? dough : prep;
                anchor.host = module != null ? module.transform : null;
                var renderer = anchor.GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.forceRenderingOff = module == null || !anchor.SnapToHost(false) || legacy;
            }
        }

        private FurnitureSO compactWorktop;

        private FurnitureSO CompactWorktop(FurnitureSO template)
        {
            if (compactWorktop == null)
            {
                compactWorktop = Instantiate(template);
                compactWorktop.kitchenModuleWidth = compactWorktop.sizeX = 1;
                compactWorktop.kitchenModuleDepth = compactWorktop.sizeY = 1;
                compactWorktop.workSurfaceSlots = 1;
            }
            return compactWorktop;
        }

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

        private void Update()
        {
            ProcessEscapeInBuildMode();
        }

        internal bool ProcessEscapeInBuildMode(bool? escapePressedOverride = null)
        {
            if (!isBuildMode) return false;
            if (!UI.EscapeRouter.TryConsume(UI.EscapePriority.Panel, escapePressedOverride)) return false;

            if (selectedFurniture != null || IsMovingExistingObject)
            {
                CancelSelection();
            }
            else
            {
                SetBuildMode(false);
            }
            return true;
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
            if (compactWorktop != null) DestroyBuildObject(compactWorktop);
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
            if (furnitureLayoutInitialized) EnsureCashDesk();
        }

        /// <summary>
        /// Decide una sola vez entre partida nueva, continuación con snapshot y adopción
        /// de una partida antigua. Nunca reorganiza una partida existente.
        /// </summary>
        public void InitializeFurnitureLayout()
        {
            if (furnitureLayoutInitialized || snapshotCaptureBlocked) return;

            var saves = Save.SaveManager.Instance;
            SaveData save = saves != null ? saves.CurrentSave : null;

            if (save == null)
            {
                furnitureLayoutInitialized = true;
                ApplyNewGameStarterLayout(null);
                return;
            }

            if (save.hasSavedFurnitureLayout)
            {
                RestoreFromSave(save);
                if (!furnitureLayoutInitialized) return;
                if (!save.starterLayoutInitialized)
                {
                    save.starterLayoutInitialized = true;
                    save.starterLayoutVersion = KitchenLayoutPlan.Version;
                    saves.MarkDirty();
                }
                return;
            }

            furnitureLayoutInitialized = true;
            if (save.starterLayoutInitialized)
            {
                // Partida existente sin snapshot (p. ej. guardado antiguo).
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

        /// <summary>Mesón del comedor donde vive la caja registradora. Viene incluido: no se compra ni se vende.</summary>
        public const string CashDeskID = "mesa_caja";

        public static bool IsCashDesk(GridObject obj) =>
            obj != null && obj.furnitureData != null && obj.furnitureData.furnitureID == CashDeskID;

        /// <summary>
        /// Deja un mesón de caja en el comedor (pedido del dueño 2026-12-25: la caja no va en la cocina).
        /// Las partidas antiguas lo reciben en el primer lugar libre; si no cabe, la caja sigue en el despacho.
        /// </summary>
        public GridObject EnsureCashDesk()
        {
            GridObject desk = activeFurniture.Find(o => IsCashDesk(o) && !o.IsBeingDestroyed && !o.RemovalPending);
            if (desk == null)
            {
                var data = Resources.Load<FurnitureSO>("Furniture/" + CashDeskID);
                if (data != null && GridManager.Instance != null && TryFindCashDeskCell(data, out Vector2Int cell))
                {
                    desk = CreateFunctionalFurniture(data);
                    desk.name = "Mesa_Caja";
                    desk.instanceID = System.Guid.NewGuid().ToString("N");
                    activeFurniture.Add(desk);
                    desk.Setup(data, cell, 0);
                    EnsurePlayerOnFreeCellAfterRestore();
                    if (Save.SaveManager.Instance != null) Save.SaveManager.Instance.MarkDirty();
                }
            }
            Core.RestaurantBootstrap.EnsureRestaurantCashRegister();
            return desk;
        }

        private bool TryFindCashDeskCell(FurnitureSO data, out Vector2Int cell)
        {
            var grid = GridManager.Instance;
            bool Fits(Vector2Int c) =>
                grid.IsAreaAvailable(c.x, c.y, data.GridWidth, data.GridDepth) &&
                grid.IsAreaUnlocked(c.x, c.y, data.GridWidth, data.GridDepth) &&
                grid.IsAreaInAllowedZones(c.x, c.y, data.GridWidth, data.GridDepth, data.allowedZones) &&
                !DiningLayoutPlan.EntranceThreshold.Overlaps(new RectInt(c, new Vector2Int(data.GridWidth, data.GridDepth))) &&
                ValidateNavigationSafety(c.x, c.y, data.GridWidth, data.GridDepth);

            cell = DiningLayoutPlan.CashDeskCell;
            if (Fits(cell)) return true;
            RectInt room = DiningLayoutPlan.DiningBounds;
            for (int y = room.yMin; y < room.yMax; y++)
                for (int x = room.xMin; x <= room.xMax - data.GridWidth; x++)
                {
                    cell = new Vector2Int(x, y);
                    if (Fits(cell)) return true;
                }
            return false;
        }

        /// <summary>
        /// R1 / R37: El modo construcción solo está permitido dentro del restaurante (02_Restaurant),
        /// nunca en la ciudad (05_Vicuna), interiores de tienda (04_ShopInterior) u otras escenas.
        /// En escenas temporales de pruebas EditMode (sin nombre o InitTestScene*) se permite probar la lógica.
        /// </summary>
        public static bool IsBuildModeAllowedInActiveScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return IsBuildModeAllowedInScene(sceneName);
        }

        public static bool IsBuildModeAllowedInScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) ||
                sceneName.StartsWith("InitTestScene", System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.RestaurantSceneName, System.StringComparison.OrdinalIgnoreCase);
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
                Shader shader = (Shader.Find("Sprites/Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Unlit/Color"));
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

        public bool BlocksRestrictedPassage(int startX, int startY, int sizeX, int sizeY, bool allowDoorways = false)
        {
            var grid = GridManager.Instance;
            if (grid == null) return false;

            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    if (IsKitchenCentralCorridorCell(grid, x, y)) return true;
                    if (!allowDoorways && IsDiningDoorwayCell(x, y)) return true;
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

        /// <summary>
        /// Mesas y sillas son mobiliario de sala: su huella jamás puede caer en la zona
        /// Exterior (el vacío negro alrededor del edificio en 02_Restaurant, R37).
        /// </summary>
        private static bool IsSeatFurniture(FurnitureSO furniture)
        {
            return furniture != null &&
                (furniture.category == FurnitureCategory.Mesa || furniture.category == FurnitureCategory.Silla);
        }

        internal static bool FootprintTouchesOutsideBuilding(GridManager grid, Vector2Int origin, int sizeX, int sizeY)
        {
            if (grid == null) return false;
            for (int x = origin.x; x < origin.x + sizeX; x++)
            {
                for (int y = origin.y; y < origin.y + sizeY; y++)
                {
                    ZoneType zone = grid.GetZoneAt(x, y);
                    if (zone == ZoneType.Exterior || zone == ZoneType.Market) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// R18 / R37: Nada puede colocarse fuera de la huella del restaurante (ZoneType.Exterior),
        /// salvo puertas en el vano de acceso. La franja comercial por defecto (marketBounds) también
        /// queda fuera del edificio, salvo muebles que declaren explícitamente ZoneType.Market.
        /// Las celdas de expansión Market desbloqueadas quedan fuera de marketBounds y se validan por
        /// allowedZones/isUnlocked en las comprobaciones normales.
        /// </summary>
        internal static bool IsFurnitureAllowedInBuildingFootprint(GridManager grid, FurnitureSO furniture, Vector2Int origin, int sizeX, int sizeY)
        {
            if (grid == null) return true;
            bool isDoor = KitchenModuleRules.IsDoor(furniture);
            bool allowsMarket = furniture != null && furniture.allowedZones != null && furniture.allowedZones.Contains(ZoneType.Market);
            for (int x = origin.x; x < origin.x + sizeX; x++)
            {
                for (int y = origin.y; y < origin.y + sizeY; y++)
                {
                    ZoneType zone = grid.GetZoneAt(x, y);
                    if (zone == ZoneType.Exterior)
                    {
                        if (isDoor && IsDiningDoorwayCell(x, y)) continue;
                        return false;
                    }
                    if (zone == ZoneType.Market && !allowsMarket && grid.marketBounds.Contains(new Vector2Int(x, y)))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        internal static bool HasCustomerInFootprint(GridManager grid, int startX, int startY, int sizeX, int sizeY)
        {
            if (grid == null) return false;
            var customers = Object.FindObjectsByType<VillaDelChef.Customers.CustomerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < customers.Length; i++)
            {
                var customer = customers[i];
                if (customer == null || !customer.isActiveAndEnabled) continue;

                Vector2Int worldCell = grid.WorldToGrid(customer.transform.position);
                if (IsCellInsideFootprint(worldCell, startX, startY, sizeX, sizeY)) return true;

                if (customer.assignedChair != null &&
                    IsCellInsideFootprint(customer.assignedChair.gridPosition, startX, startY, sizeX, sizeY))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsCellInsideFootprint(Vector2Int cell, int startX, int startY, int sizeX, int sizeY)
        {
            return cell.x >= startX && cell.x < startX + sizeX &&
                   cell.y >= startY && cell.y < startY + sizeY;
        }

        public static bool CanPurchaseFurniture(string id, bool cropsUnlocked) =>
            id != CashDeskID && (cropsUnlocked || (id != "station_horno" && id != "station_horno_stone"));

        public static bool CanPurchaseFurniture(string id) =>
            CanPurchaseFurniture(id, Managers.ExpansionManager.Instance != null &&
                Managers.ExpansionManager.Instance.IsExpansionUnlocked("exp_crops"));

        public void SelectFurnitureToBuild(FurnitureSO furniture)
        {
            if (!IsBuildModeAllowedInActiveScene()) return;
            cashConfirmation.Clear();
            if (furniture != null && !CanPurchaseFurniture(furniture.furnitureID) &&
                !HasPendingFurniture(furniture.furnitureID)) return;
            if (!isBuildMode) SetBuildMode(true);

            if (movingObject != null) CancelSelection();
            selectedFurniture = furniture;
            selectionFrame = Time.frameCount;
            // El siguiente A coloca la vista previa en vez de volver a pulsar la tarjeta.
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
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
                if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                return true;
            }
            string alias = GetFurnitureAlias(furnitureID);
            if (!string.IsNullOrEmpty(alias) && list.Remove(alias))
            {
                if (Save.SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null) saveManagerRef2.MarkDirty();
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

        // El movimiento confirmado deja los aparatos libres. Solo cancelar revierte el desmontaje.
        private readonly List<System.Action> restoreSupports = new List<System.Action>();

        private void RememberSupports(GridObject obj)
        {
            restoreSupports.Clear();
            if (obj is KitchenWorkSurface surface)
            {
                foreach (var pair in surface.MountedItems)
                {
                    var item = pair.Value;
                    int slot = pair.Key;
                    restoreSupports.Add(() =>
                    {
                        if (item != null && surface != null) surface.Mount(item, slot);
                    });
                }
            }

            var host = obj.GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>();
            if (host == null) return;
            foreach (string id in host.GetSlotIds())
            {
                var occupant = host.GetOccupant(id);
                if (occupant == null || occupant.GetComponent<VillaDelChef.Cooking.DishInstance>() != null) continue;
                var offset = occupant.transform.localPosition;
                restoreSupports.Add(() =>
                {
                    if (occupant == null || host == null) return;
                    var item = occupant.GetComponent<GridObject>();
                    if (item != null) host.MountGridObject(item, id);
                    else host.PlaceInSlot(id, occupant, offset, alignToSupportPoint: false);
                });
            }
        }

        private void RemountPendingSupportsIfAny()
        {
            if (restoreSupports == null || restoreSupports.Count == 0) return;
            var pending = new System.Collections.Generic.List<System.Action>(restoreSupports);
            restoreSupports.Clear();
            for (int i = 0; i < pending.Count; i++)
            {
                var restore = pending[i];
                if (restore == null) continue;
                try
                {
                    restore();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[BuildManager] No se pudo remontar un soporte tras mover: {ex.Message}");
                }
            }
        }

        private void RestoreMovingTableOriginalChairs(VillaDelChef.Restaurant.Table table)
        {
            if (table == null) return;
            if (movingTableOriginalChairs.Count == 0)
            {
                table.AutoDetectAdjacentChairs();
                return;
            }

            table.RestoreChairLinks(movingTableOriginalChairs);
        }

        private void ReevaluateChairsLeftBehindAfterTableMove(VillaDelChef.Restaurant.Table movedTable)
        {
            if (movingTableOriginalChairs.Count == 0) return;

            for (int i = 0; i < movingTableOriginalChairs.Count; i++)
            {
                var chair = movingTableOriginalChairs[i];
                if (chair == null || chair.IsBeingDestroyed) continue;

                // Si la silla quedó vinculada a la mesa movida en su nueva posición, se conserva.
                if (chair.attachedTable == movedTable) continue;

                // La silla quedó atrás: desvincular limpiamente y re-evaluar su entorno.
                if (chair.attachedTable != null && chair.attachedTable != movedTable)
                {
                    chair.attachedTable.UnregisterChair(chair);
                }
                if (chair.attachedTable == movedTable)
                {
                    movedTable.UnregisterChair(chair);
                }
                chair.attachedTable = null;
                chair.AutoDetectAdjacentTable();
            }

            movingTableOriginalChairs.Clear();
        }

        private void RestoreCountertopPreviousState(
            GridObject item,
            KitchenWorkSurface prevSurfaceHost,
            int prevSurfaceSlot,
            VillaDelChef.Restaurant.FurnitureSocketHost prevSocketHost,
            string prevSocketSlotId,
            Vector2Int prevGridPos,
            int prevRotation,
            bool prevAwaitingSurface)
        {
            if (item == null) return;

            bool restored = false;
            try
            {
                // Limpiar montaje temporal fallido.
                if (item.SurfaceHost is var currentSurface && currentSurface != null) currentSurface.Detach(item);
                if (item.SocketSurfaceHost != null && !string.IsNullOrEmpty(item.SocketSurfaceSlotId))
                {
                    var socketHost = item.SocketSurfaceHost;
                    socketHost.ReleaseItem(item.gameObject);
                    if (item.SocketSurfaceHost != null) item.ClearSocketSurface(markAwaiting: false);
                }
                else if (item.SocketSurfaceHost != null)
                {
                    item.ClearSocketSurface(markAwaiting: false);
                }

                item.AwaitingSurface = prevAwaitingSurface;
                item.gridPosition = prevGridPos;
                item.ApplyRotationVisuals(prevRotation);

                if (prevSurfaceHost != null)
                {
                    restored = prevSurfaceHost.Mount(item, prevSurfaceSlot);
                }
                else if (prevSocketHost != null && !string.IsNullOrEmpty(prevSocketSlotId))
                {
                    restored = prevSocketHost.MountGridObject(item, prevSocketSlotId);
                }

                if (!restored)
                {
                    if (item.SurfaceHost != null) item.SurfaceHost.Detach(item);
                    item.SurfaceHost = null;
                    item.SurfaceSlot = -1;
                    if (item.SocketSurfaceHost != null) item.ClearSocketSurface(markAwaiting: false);
                    item.AwaitingSurface = prevAwaitingSurface;
                    item.gameObject.SetActive(true);
                    item.Setup(item.furnitureData, prevGridPos, prevRotation);
                    item.UpdateWorldPosition();
                }
                else
                {
                    item.gameObject.SetActive(true);
                    item.UpdateWorldPosition();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BuildManager] No se pudo restaurar el aparato de encimera a su estado anterior: {ex.Message}");
                if (item != null)
                {
                    item.gameObject.SetActive(true);
                    try
                    {
                        item.SurfaceHost = null;
                        item.SurfaceSlot = -1;
                        item.AwaitingSurface = prevAwaitingSurface;
                        if (item.furnitureData != null)
                        {
                            item.Setup(item.furnitureData, prevGridPos, prevRotation);
                        }
                        item.UpdateWorldPosition();
                    }
                    catch (System.Exception recoveryError)
                    {
                        Debug.LogWarning($"[BuildManager] Fallo tambien la recuperacion del aparato de encimera sin soporte: {recoveryError.Message}");
                    }
                }
            }

            RefreshKitchenJoins();
        }

        public void StartMovingObject(GridObject obj)
        {
            if (!IsBuildModeAllowedInActiveScene()) return;
            if (obj == null || obj == movingObject || obj.RemovalPending || !obj.playerMovable || obj.furnitureData == null) return;

            var appliance = obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>();
            if ((appliance != null && appliance.BlocksBuilding) ||
                obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef3 && floatingTextManagerRef3 != null) floatingTextManagerRef3.ShowWarning("Termina la cocina y despeja el mesón antes de mover o vender.", obj.transform.position + Vector3.up);
                return;
            }


            // F15: No permitir mover mesas o sillas con comensales activos
            if (obj is VillaDelChef.Restaurant.Table table && table.BlocksBuilding)
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef4 && floatingTextManagerRef4 != null) floatingTextManagerRef4.ShowWarning("No puedes mover una mesa ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return;
            }
            if (obj is VillaDelChef.Restaurant.Chair chair && (chair.isOccupied || (chair.attachedTable != null && chair.attachedTable.BlocksBuilding)))
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef5 && floatingTextManagerRef5 != null) floatingTextManagerRef5.ShowWarning("No puedes mover una silla ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return;
            }

            // Los objetos apoyados en sockets se desvinculan ANTES de ocultar/desplazar el mueble:
            // nunca deben viajar ni morir con la superficie que se mueve.
            RememberSupports(obj);
            DetachOccupantsBeforeRemoval(obj);

            if (!isBuildMode) SetBuildMode(true);
            if (movingObject != null) CancelSelection();

            movingTableOriginalChairs.Clear();

            // F15: Desvincular asociaciones antes de desplazar
            if (obj is VillaDelChef.Restaurant.Table tbl)
            {
                for (int i = 0; i < tbl.chairs.Count; i++)
                {
                    var originalChair = tbl.chairs[i];
                    if (originalChair != null && !originalChair.IsBeingDestroyed)
                    {
                        movingTableOriginalChairs.Add(originalChair);
                    }
                }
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
            RefreshKitchenJoins();

            CreateOrUpdateGhost();
        }

        public void RotateSelection()
        {
            if (IsCashDesk(movingObject)) return; // el mesón de la caja solo tiene vista de frente
            cashConfirmation.Clear();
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

            if(KitchenModuleRules.IsCounterAppliance(selectedFurniture))
            {
                isCurrentPosValid = CountertopTarget(gridPos, out var host, out int slot, out var sockets, out var socketId);
                ghostPreviewInstance.transform.position = !isCurrentPosValid ? GridManager.Instance.GridToWorld(gridPos)
                    : host is KitchenWorkSurface surface ? surface.Anchor(slot) : sockets.GetSocket(socketId).position;
                foreach(var renderer in ghostPreviewInstance.GetComponentsInChildren<SpriteRenderer>())renderer.color=isCurrentPosValid?new Color(0.2f,1,0.3f,0.65f):new Color(1,0.2f,0.2f,0.65f);
                return;
            }
            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.GridWidth : selectedFurniture.GridDepth;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.GridDepth : selectedFurniture.GridWidth;

            ghostPreviewInstance.transform.position = GridManager.Instance.GridToWorld(gridPos, sizeX, sizeY);

            isCurrentPosValid = ValidatePlacementAt(gridPos, selectedFurniture, currentRotation, movingObject);

            // Update ghost tint / color
            SpriteRenderer[] renderers = ghostPreviewInstance.GetComponentsInChildren<SpriteRenderer>();
            Color tintColor = isCurrentPosValid ? ValidGhostTint : InvalidGhostTint;
            foreach (var r in renderers)
            {
                r.color = tintColor;
            }
        }

        private bool ValidatePlacementAt(Vector2Int gridPos, FurnitureSO furniture, int rotation, GridObject ignoreObject)
        {
            if (furniture == null || GridManager.Instance == null) return false;

            int sizeX = (rotation % 180 == 0) ? furniture.GridWidth : furniture.GridDepth;
            int sizeY = (rotation % 180 == 0) ? furniture.GridDepth : furniture.GridWidth;

            bool isFloor = furniture.category == FurnitureCategory.Piso;
            bool isDoor = KitchenModuleRules.IsDoor(furniture);
            bool areaAvailable = isFloor
                ? IsFloorPlacementAreaValid(gridPos, sizeX, sizeY)
                : GridManager.Instance.IsAreaAvailable(gridPos.x, gridPos.y, sizeX, sizeY, ignoreObject);
            bool zoneAllowed = GridManager.Instance.IsAreaInAllowedZones(gridPos.x, gridPos.y, sizeX, sizeY, furniture.allowedZones);
            bool isAreaUnlocked = GridManager.Instance.IsAreaUnlocked(gridPos.x, gridPos.y, sizeX, sizeY);
            bool blocksPassage = !isFloor && BlocksRestrictedPassage(gridPos.x, gridPos.y, sizeX, sizeY, allowDoorways: isDoor);
            // R18 / R37: Ningún mueble ni piso puede colocarse en el vacío exterior de 02_Restaurant,
            // y mesas/sillas tampoco en Market aunque su SO no declare allowedZones.
            bool insideBuildingFootprint = IsFurnitureAllowedInBuildingFootprint(GridManager.Instance, furniture, gridPos, sizeX, sizeY);
            bool seatZoneAllowed = !IsSeatFurniture(furniture)
                || !FootprintTouchesOutsideBuilding(GridManager.Instance, gridPos, sizeX, sizeY);
            bool customerInFootprint = !isFloor && HasCustomerInFootprint(GridManager.Instance, gridPos.x, gridPos.y, sizeX, sizeY);

            bool valid = areaAvailable && zoneAllowed && isAreaUnlocked && !blocksPassage
                && insideBuildingFootprint && seatZoneAllowed && !customerInFootprint;

            // El fantasma también se pinta rojo si la colocación cortaría una ruta crítica
            // (mesa, estación, puerta de cocina o entrada) o si el dibujo invadiría al vecino.
            if (valid && !isFloor && !isDoor)
            {
                valid = IsNavigationSafeForPlacement(gridPos.x, gridPos.y, sizeX, sizeY);
            }
            if (valid && !isFloor && !isDoor)
            {
                valid = !GhostWouldVisuallyCollide(gridPos, sizeX, sizeY);
            }
            return valid;
        }

        private readonly OperatingCashConfirmation cashConfirmation = new OperatingCashConfirmation();
        private Vector2Int warnedCell;
        private int selectionFrame = -1;

        internal void SubmitPlacement()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (selectionFrame != Time.frameCount && (events == null || events.currentSelectedGameObject == null))
                TryPlaceObject();
        }

        private bool ConfirmFurniturePurchase(EconomyManager economy)
        {
            const float duration = 8f;
            if (currentHoverGrid != warnedCell) cashConfirmation.Clear();
            if (cashConfirmation.CanProceed(selectedFurniture, selectedFurniture.cost, economy.Coins, duration))
                return true;

            warnedCell = currentHoverGrid;
            string message = cashConfirmation.Warning + (cashConfirmation.Blocked ? "" : " Repite la colocación en la misma casilla para confirmar.");
            if (!UI.HUDController.NotifyPlayer(message, duration) && UI.FloatingTextManager.Instance != null)
                UI.FloatingTextManager.Instance.ShowWarning(message, GridManager.Instance.GridToWorld(currentHoverGrid, 1, 1));
            return false;
        }

        public bool TryPlaceObject()
        {
            if (!IsBuildModeAllowedInActiveScene()) return false;
            if (selectedFurniture == null) return false;
            if (!isCurrentPosValid) return false;
            if(KitchenModuleRules.IsCounterAppliance(selectedFurniture))return TryPlaceCountertop();
            if (!ValidatePlacementAt(currentHoverGrid, selectedFurniture, currentRotation, movingObject)) return false;

            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.GridWidth : selectedFurniture.GridDepth;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.GridDepth : selectedFurniture.GridWidth;

            if (selectedFurniture.category != FurnitureCategory.Piso &&
                HasCustomerInFootprint(GridManager.Instance, currentHoverGrid.x, currentHoverGrid.y, sizeX, sizeY))
            {
                return false;
            }

            bool isDoorPlace = KitchenModuleRules.IsDoor(selectedFurniture);
            if (selectedFurniture.category != FurnitureCategory.Piso &&
                BlocksRestrictedPassage(currentHoverGrid.x, currentHoverGrid.y, sizeX, sizeY, allowDoorways: isDoorPlace))
            {
                return false;
            }

            // Verify navigation safety: do not block critical restaurant pathways (floors and doors never block)
            if (selectedFurniture.category != FurnitureCategory.Piso && !isDoorPlace && !ValidateNavigationSafety(currentHoverGrid.x, currentHoverGrid.y, sizeX, sizeY))
            {
                Debug.LogWarning("[BuildManager] Este objeto bloquearía el paso.");
                if (GridManager.Instance != null)
                {
                    Vector3 worldPos = GridManager.Instance.GridToWorld(currentHoverGrid, sizeX, sizeY);
                    if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning("Este objeto bloquearía el paso.", worldPos + Vector3.up * 0.8f);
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
                    if (!CanPurchaseFurniture(selectedFurniture.furnitureID)) return false;
                    int currentLevel = Progression.ProgressionManager.Instance != null ? Progression.ProgressionManager.Instance.CurrentLevel : 1;
                    if (selectedFurniture.unlockLevel > currentLevel)
                    {
                        Debug.LogWarning($"[BuildManager] Nivel insuficiente para comprar {selectedFurniture.furnitureName}. Requiere nivel {selectedFurniture.unlockLevel}, actual: {currentLevel}.");
                        if (GridManager.Instance != null)
                        {
                            Vector3 worldPos = GridManager.Instance.GridToWorld(currentHoverGrid, sizeX, sizeY);
                            if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.ShowWarning($"Requiere Nivel {selectedFurniture.unlockLevel}", worldPos + Vector3.up * 0.8f);
                        }
                        return false;
                    }

                    if (EconomyManager.Instance != null && !EconomyManager.Instance.HasCoins(selectedFurniture.cost))
                    {
                        Debug.Log("[BuildManager] Not enough coins!");
                        return false;
                    }
                    if (EconomyManager.Instance != null && (!ConfirmFurniturePurchase(EconomyManager.Instance) ||
                        !EconomyManager.Instance.SpendCoins(selectedFurniture.cost)))
                    {
                        return false;
                    }
                }
            }

            GridObject gridObj = null;
            bool wasMovingObject = movingObject != null;

            if (movingObject != null)
            {
                movingObject.gameObject.SetActive(true);
                gridObj = movingObject;
                movingObject = null;
                // restoreSupports se remontan tras colocar el mueble en su nueva posición.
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
                    if (wasMovingObject)
                    {
                        ReevaluateChairsLeftBehindAfterTableMove(table);
                    }
                }
                else if (gridObj is VillaDelChef.Restaurant.Chair chair)
                {
                    chair.AutoDetectAdjacentTable();
                }

                // Si se movió un mesón (KitchenWorkSurface), remontar aparatos desmontados temporalmente.
                // Para mesas y otros FurnitureSocketHost NO se remontan: comportamiento original (quedan desvinculados).
                if (wasMovingObject)
                {
                    if (gridObj is KitchenWorkSurface)
                        RemountPendingSupportsIfAny();
                    else
                        restoreSupports.Clear();

                    movingTableOriginalChairs.Clear();
                }

                // Consume pending item ONLY after successful placement
                if (isPlacingPending)
                {
                    ConsumePendingFurniture(selectedFurniture.furnitureID);
                }

                if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                if (!wasMovingObject && !isPlacingPending) Save.SaveManager.Instance?.RequestSaveSoon("compra_mueble");
                RefreshKitchenJoins();
                GameEvents.TriggerFurniturePlaced(selectedFurniture, currentHoverGrid);
                GameEvents.TriggerQuestProgressMade(QuestType.BuyFurniture, selectedFurniture.furnitureID, 1);
                CancelSelection();
                if (VillaDelChef.UI.BuildUI.Instance is var buildUIRef && buildUIRef != null) buildUIRef.PopulateCatalog();
                return true;
            }
            else
            {
                // Revert direct purchase if object creation failed
                if (!isPlacingPending && movingObject == null && EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCoins(selectedFurniture.cost, CoinSource.Reembolso);
                }
                return false;
            }
        }

        private bool LastServiceStation(GridObject obj)
        {
            bool Stove(GridObject item) => item is VillaDelChef.Cooking.CookingStation stove
                && stove.stationType == StationType.Cocina;
            bool Fridge(GridObject item) => item is VillaDelChef.Preservation.ColdStorageStation cold
                && cold.furnitureData != null && cold.furnitureData.furnitureID != "station_congelador"
                && IsRefrigerator(cold);
            bool HasOther(System.Func<GridObject, bool> matches) => activeFurniture.Exists(other =>
                other != null && other != obj && !other.RemovalPending && !other.IsBeingDestroyed
                && other.isActiveAndEnabled && matches(other));

            string label = obj is VillaDelChef.Restaurant.DeliveryCounter ? "un mostrador de entrega"
                : IsCashDesk(obj) ? "la caja"
                : Stove(obj) && !HasOther(Stove) ? "una cocina"
                : Fridge(obj) && !HasOther(Fridge) ? "un refrigerador" : null;
            if (label == null) return false;
            if (UI.FloatingTextManager.Instance != null)
                UI.FloatingTextManager.Instance.ShowWarning($"Conserva {label} para el servicio.", obj.transform.position + Vector3.up);
            return true;
        }

        public bool SellObject(GridObject obj)
        {
            if (obj == null || obj.RemovalPending || obj.furnitureData == null) return false;
            if (LastServiceStation(obj)) return false;

            if (obj is KitchenWorkSurface worktop)
            {
                var sockets = worktop.GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>();
                if (worktop.HasMounted || (sockets != null && sockets.HasMountedGridObjects()))
                {
                    var feedback = VillaDelChef.UI.FloatingTextManager.Instance;
                    if (feedback != null) feedback.ShowWarning("Retira los aparatos antes de vender el mesón.", obj.transform.position + Vector3.up);
                    return false;
                }
            }

            var appliance = obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>();
            if ((appliance != null && appliance.BlocksBuilding) ||
                obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef3 && floatingTextManagerRef3 != null) floatingTextManagerRef3.ShowWarning("Termina la cocina y despeja el mesón antes de mover o vender.", obj.transform.position + Vector3.up);
                return false;
            }


            // F15: No permitir vender mesas o sillas ocupadas
            if (obj is VillaDelChef.Restaurant.Table table && table.BlocksBuilding)
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef4 && floatingTextManagerRef4 != null) floatingTextManagerRef4.ShowWarning("No puedes vender una mesa ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return false;
            }
            if (obj is VillaDelChef.Restaurant.Chair chair && (chair.isOccupied || (chair.attachedTable != null && chair.attachedTable.BlocksBuilding)))
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef5 && floatingTextManagerRef5 != null) floatingTextManagerRef5.ShowWarning("No puedes vender una silla ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return false;
            }

            // F15: Desvincular sillas antes de vender la mesa.
            // Se conserva la lista liberada para reevaluarla cuando la mesa ya no ocupe la grilla.
            obj.RemovalPending = true;
            List<VillaDelChef.Restaurant.Chair> releasedChairs = null;
            if (obj is VillaDelChef.Restaurant.Table tbl)
            {
                var linked = movingObject == obj ? movingTableOriginalChairs : tbl.chairs;
                if (linked.Count > 0) releasedChairs = new List<VillaDelChef.Restaurant.Chair>(linked);
                tbl.UnlinkAllChairs();
            }
            else if (obj is VillaDelChef.Restaurant.Chair chr && chr.attachedTable != null)
            {
                chr.attachedTable.UnregisterChair(chr);
            }

            // Desvincular antes de destruir: los objetos apoyados sobreviven a la venta.
            if (obj.SocketSurfaceHost != null) obj.SocketSurfaceHost.Remove(obj.gameObject);
            DetachOccupantsBeforeRemoval(obj);

            // La venta nunca reembolsa más que el costo pagado por el mueble.
            int refund = Mathf.Clamp(obj.furnitureData.sellPrice, 0, obj.furnitureData.cost);
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(refund, CoinSource.VentaMueble);
            }

            if (obj.SurfaceHost is var kitchenWorkSurfaceRef && kitchenWorkSurfaceRef != null) kitchenWorkSurfaceRef.Detach(obj);
            activeFurniture.Remove(obj);
            RefreshKitchenJoins();
            obj.UnregisterFromGrid();

            if (movingObject == obj)
            {
                restoreSupports.Clear();
                movingTableOriginalChairs.Clear();
                movingObject = null;
                selectedFurniture = null;
                if (ghostPreviewInstance != null)
                {
                    DestroyBuildObject(ghostPreviewInstance);
                    ghostPreviewInstance = null;
                }
            }

            GameEvents.TriggerFurnitureSold(obj.furnitureData);
            Save.SaveManager.Instance?.RequestSaveSoon("venta_mueble");
            DestroyBuildObject(obj.gameObject);
            ReevaluateReleasedChairs(releasedChairs);
            return true;
        }

        /// <summary>
        /// Tras vender una mesa, las sillas que liberó deben reevaluar su entorno: pueden
        /// vincularse a otra mesa adyacente o recuperar su orientación por defecto, en vez
        /// de quedar huérfanas apuntando a una mesa destruida.
        /// </summary>
        private static void ReevaluateReleasedChairs(List<VillaDelChef.Restaurant.Chair> releasedChairs)
        {
            if (releasedChairs == null) return;
            for (int i = 0; i < releasedChairs.Count; i++)
            {
                var chair = releasedChairs[i];
                if (chair == null || chair.IsBeingDestroyed || !chair.gameObject.activeInHierarchy) continue;
                chair.AutoDetectAdjacentTable();
            }
        }

        public bool StoreObject(GridObject obj)
        {
            if (obj == null || obj.RemovalPending || obj.furnitureData == null) return false;
            if (LastServiceStation(obj)) return false;

            var appliance = obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>();
            if ((appliance != null && appliance.BlocksBuilding) ||
                obj is VillaDelChef.Cooking.CookingStation stove && stove.currentState != VillaDelChef.Cooking.StationState.Idle ||
                obj is VillaDelChef.Restaurant.DeliveryCounter counter && (counter.readyDishes.Count > 0 || counter.HasKitchenReservations))
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef3 && floatingTextManagerRef3 != null) floatingTextManagerRef3.ShowWarning("Termina la cocina y despeja el mesón antes de almacenar.", obj.transform.position + Vector3.up);
                return false;
            }

            // No permitir almacenar mesas o sillas ocupadas
            if (obj is VillaDelChef.Restaurant.Table table && table.BlocksBuilding)
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef4 && floatingTextManagerRef4 != null) floatingTextManagerRef4.ShowWarning("No puedes almacenar una mesa ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return false;
            }
            if (obj is VillaDelChef.Restaurant.Chair chair && (chair.isOccupied || (chair.attachedTable != null && chair.attachedTable.BlocksBuilding)))
            {
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef5 && floatingTextManagerRef5 != null) floatingTextManagerRef5.ShowWarning("No puedes almacenar una silla ocupada.", obj.transform.position + Vector3.up * 0.5f);
                return false;
            }

            // Desvincular sillas antes de almacenar la mesa
            obj.RemovalPending = true;
            List<VillaDelChef.Restaurant.Chair> releasedChairs = null;
            if (obj is VillaDelChef.Restaurant.Table tbl)
            {
                var linked = movingObject == obj ? movingTableOriginalChairs : tbl.chairs;
                if (linked.Count > 0) releasedChairs = new List<VillaDelChef.Restaurant.Chair>(linked);
                tbl.UnlinkAllChairs();
            }
            else if (obj is VillaDelChef.Restaurant.Chair chr && chr.attachedTable != null)
            {
                chr.attachedTable.UnregisterChair(chr);
            }

            // Desvincular antes de almacenar: los objetos apoyados sobreviven y quedan
            // a la espera de otra superficie; el mueble sí vuelve al almacén.
            if (obj.SocketSurfaceHost != null) obj.SocketSurfaceHost.Remove(obj.gameObject);
            DetachOccupantsBeforeRemoval(obj);

            string furnID = obj.furnitureData.furnitureID;
            if (obj.SurfaceHost is var kitchenWorkSurfaceRef && kitchenWorkSurfaceRef != null) kitchenWorkSurfaceRef.Detach(obj);
            activeFurniture.Remove(obj);
            RefreshKitchenJoins();
            obj.UnregisterFromGrid();

            // Guardar en el almacén persistente (pendingFurnitureToPlace)
            var list = ResolvePendingList();
            if (list != null)
            {
                list.Add(furnID);
                if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            }

            Vector3 worldPos = obj.transform.position;
            if (movingObject == obj)
            {
                restoreSupports.Clear();
                movingTableOriginalChairs.Clear();
                movingObject = null;
                selectedFurniture = null;
                if (ghostPreviewInstance != null)
                {
                    DestroyBuildObject(ghostPreviewInstance);
                    ghostPreviewInstance = null;
                }
            }

            DestroyBuildObject(obj.gameObject);
            ReevaluateReleasedChairs(releasedChairs);

            if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef6 && floatingTextManagerRef6 != null) floatingTextManagerRef6.Show("📦 ¡Guardado en Almacén!", worldPos + Vector3.up * 0.8f, new Color(0.3f, 0.95f, 0.95f));
            if (VillaDelChef.Managers.AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();

            if (VillaDelChef.UI.BuildUI.Instance != null)
            {
                VillaDelChef.UI.BuildUI.Instance.PopulateCatalog();
            }

            return true;
        }

        /// <summary>
        /// Desvincula los objetos apoyados en los sockets de la superficie antes de venderla,
        /// almacenarla o moverla. Los GridObject sobreviven: quedan AwaitingSurface (a la espera
        /// de otra superficie) y nunca mueren con el mueble.
        /// </summary>
        private static void DetachOccupantsBeforeRemoval(GridObject obj)
        {
            if (obj == null) return;
            if (obj is KitchenWorkSurface surface) surface.DetachAll();
            var socketHost = obj.GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>();
            if (socketHost == null) return;
            socketHost.DetachAllOccupants();
        }

        public bool StoreCurrentMovingObject()
        {
            if (movingObject == null) return false;

            var target = movingObject;

            // Si había soportes desmontados temporalmente al mover un mesón (KitchenWorkSurface),
            // remontarlos en su posición original para aplicar la operación normal (bloqueo/reglas).
            // Para mesas y otros FurnitureSocketHost no se remontan (comportamiento original);
            // se conservan para que CancelSelection pueda restaurar si la operación falla.
            if (restoreSupports.Count > 0 && target is KitchenWorkSurface)
            {
                RemountPendingSupportsIfAny();
            }

            bool stored = StoreObject(target);
            if (!stored)
            {
                // Almacenamiento bloqueado: devolver el mueble a su lugar original.
                CancelSelection();
            }
            return stored;
        }

        public void SellCurrentMovingObject()
        {
            if (movingObject == null) return;

            var target = movingObject;

            // Si había soportes desmontados temporalmente al mover un mesón (KitchenWorkSurface),
            // remontarlos en su posición original para aplicar la operación normal (vender/bloquear según reglas).
            // Para mesas y otros FurnitureSocketHost no se remontan (comportamiento original);
            // se conservan para que CancelSelection pueda restaurar si la operación falla.
            if (restoreSupports.Count > 0 && target is KitchenWorkSurface)
            {
                RemountPendingSupportsIfAny();
            }

            bool sold = SellObject(target);
            if (sold)
            {
                // Las sillas que la mesa tenía al iniciar el movimiento quedaron desvinculadas:
                // reevaluarlas antes de descartar la lista para que no queden huérfanas.
                List<VillaDelChef.Restaurant.Chair> releasedChairs = movingTableOriginalChairs.Count > 0
                    ? new List<VillaDelChef.Restaurant.Chair>(movingTableOriginalChairs)
                    : null;
                restoreSupports.Clear();
                movingTableOriginalChairs.Clear();
                movingObject = null;
                selectedFurniture = null;
                if (ghostPreviewInstance != null)
                {
                    DestroyBuildObject(ghostPreviewInstance);
                    ghostPreviewInstance = null;
                }
                ReevaluateReleasedChairs(releasedChairs);
            }
            else
            {
                // Venta bloqueada: devolver el mueble a su lugar original.
                CancelSelection();
            }
        }

        public void CancelSelection()
        {
            cashConfirmation.Clear();
            if (movingObject != null)
            {
                movingObject.gameObject.SetActive(true);
                movingObject.RegisterWithGrid();
                movingObject.UpdateWorldPosition();
                foreach (var restore in restoreSupports) restore();

                if (movingObject is VillaDelChef.Restaurant.Table table)
                {
                    RestoreMovingTableOriginalChairs(table);
                }
                else if (movingObject is VillaDelChef.Restaurant.Chair chair)
                {
                    chair.AutoDetectAdjacentTable();
                }

                restoreSupports.Clear();
                movingTableOriginalChairs.Clear();
                movingObject = null;
                RefreshKitchenJoins();
            }

            movingTableOriginalChairs.Clear();
            selectedFurniture = null;
            isCurrentPosValid = false;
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
                // En despacho la bandeja, la loza y la comida usan 8, 9 y 10.
                sr.sortingOrder = data.category == FurnitureCategory.MesaEntrega ? 7 : 10;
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
                            doorCtrl.spriteClosed = (data.spriteFront != null ? data.spriteFront : data.shopIcon);
                            doorCtrl.spriteOpen = ResolveOpenSpriteForDoor(data);
                        }
                        else
                        {
                            col.isTrigger = false;
                            if (data.furnitureID == CashDeskID)
                            {
                                // Solo la base estorba el paso; la cubierta sobresale hacia arriba.
                                col.size = new Vector2(1.9f, 0.7f);
                                col.offset = new Vector2(0f, -0.1f);
                            }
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

            Sprite sp = (Resources.Load<Sprite>($"Decorations/{openName}") is var spriteRef && spriteRef != null ? spriteRef : Resources.Load<Sprite>(openName));
#if UNITY_EDITOR
            if (sp == null)
            {
                sp = (UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Construction/Doors/{openName}.png") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                     : UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Environment/Decorations/{openName}.png"));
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
                if (item == null || item.IsBeingDestroyed || (!item.gameObject.activeInHierarchy && item != movingObject)) continue;
                // RestaurantBootstrap and restore paths can discover the same component.
                // A repeated reference must never become a second saved piece of furniture.
                if (!serializedObjects.Add(item)) continue;
                // La estación de preparación comparte el GameObject del mesón: guardarla crearía
                // un segundo mesón encima del primero al volver a cargar.
                if (item is VillaDelChef.Cooking.CookingStation && item.GetComponent<KitchenWorkSurface>() != null) continue;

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

                    string surfaceHostID = "";
                    int surfaceSlot = item.AwaitingSurface ? -2 : -1; // Liberado, sin migración automática.
                    if (item.SurfaceHost != null)
                    {
                        surfaceHostID = item.SurfaceHost.instanceID;
                        surfaceSlot = item.SurfaceSlot;
                    }
                    else if (item.SocketSurfaceHost != null && item.SocketSurfaceHost.HostGridObject != null)
                    {
                        surfaceHostID = item.SocketSurfaceHost.HostGridObject.instanceID ?? "";
                        surfaceSlot = item.SocketSurfaceHost.GetSlotIndex(item.SocketSurfaceSlotId);
                    }

                    data.placedFurniture.Add(new PlacedFurnitureData
                    {
                        furnitureID = item.furnitureData.furnitureID,
                        gridX = item.gridPosition.x,
                        gridY = item.gridPosition.y,
                        rotationDegrees = item.rotationDegrees,
                        instanceID = item.instanceID,
                        surfaceHostID = surfaceHostID,
                        surfaceSlot = surfaceSlot,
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

            furnitureLayoutInitialized = false;
            snapshotCaptureBlocked = data.hasSavedFurnitureLayout;
            if (!data.hasSavedFurnitureLayout)
            {
                furnitureLayoutInitialized = true;
                // No snapshot: this is a legacy/adoption path. Never run the organizer.
                EnsureSceneFurnitureRegistered(true);
                LinkAllTablesToAdjacentChairs();
                VillaDelChef.Restaurant.Table.RestoreAllTablesFromSave(data);
                VillaDelChef.Restaurant.FurnitureSocketHost.RestoreAllSurfaceSlotsFromSave(data);
                RefreshKitchenJoins();
                EnsurePlayerOnFreeCellAfterRestore();
                return;
            }

            var snapshot = SanitizeFurnitureSnapshot(data.placedFurniture);
            if (snapshot.Count == 0)
            {
                if (data.placedFurniture == null || data.placedFurniture.Count != 0)
                {
                    Debug.LogWarning("[BuildManager] Snapshot de mobiliario inválido o sin entradas resolubles; adoptando mobiliario de escena para no congelar la persistencia.");
                    snapshotCaptureBlocked = false;
                    furnitureLayoutInitialized = true;
                    EnsureSceneFurnitureRegistered(true);
                    LinkAllTablesToAdjacentChairs();
                    EnsureAllCountertopSupports();
                    VillaDelChef.Restaurant.Table.RestoreAllTablesFromSave(data);
                    VillaDelChef.Restaurant.FurnitureSocketHost.RestoreAllSurfaceSlotsFromSave(data);
                    RefreshKitchenJoins();
                    EnsurePlayerOnFreeCellAfterRestore();
                    return;
                }
                snapshotCaptureBlocked = false;
                furnitureLayoutInitialized = true;
                DestroyActiveFurnitureForRestore();
                data.starterLayoutInitialized = true;
                EnsurePlayerOnFreeCellAfterRestore();
                return;
            }

            // 3. Pre-validar si los muebles del snapshot se pueden resolver antes de destruir la escena
            List<System.Tuple<PlacedFurnitureData, FurnitureSO>> toReconstruct = new List<System.Tuple<PlacedFurnitureData, FurnitureSO>>();
            List<string> unresolved = new List<string>();
            foreach (var entry in snapshot)
            {
                if (entry == null || string.IsNullOrEmpty(entry.furnitureID)) continue;
                var furnSO = (Resources.Load<FurnitureSO>($"Furniture/{entry.furnitureID}") is var furnitureSORef && furnitureSORef != null ? furnitureSORef
                             : (Resources.Load<FurnitureSO>(entry.furnitureID) is var furnitureSORef2 && furnitureSORef2 != null ? furnitureSORef2
                             : NPC.VendorController.ResolvePlaceableFurniture(entry.furnitureID)));
                if (furnSO != null)
                {
                    if (entry.furnitureID == "kitchen_worktop" && !string.IsNullOrEmpty(entry.instanceID)
                        && entry.instanceID.StartsWith(CompactPrefix, System.StringComparison.Ordinal))
                        furnSO = CompactWorktop(furnSO);
                    toReconstruct.Add(new System.Tuple<PlacedFurnitureData, FurnitureSO>(entry, furnSO));
                }
                else
                {
                    unresolved.Add(entry.furnitureID + "@" + entry.gridX + "," + entry.gridY);
                }
            }

            if (unresolved.Count > 0)
            {
                Debug.LogWarning($"[BuildManager] Muebles desconocidos omitidos: {string.Join(", ", unresolved)}");
            }

            // Si todo el catálogo guardado falta, conservar la escena en vez de vaciarla.
            if (toReconstruct.Count == 0) EnsureSceneFurnitureRegistered(true);
            else DestroyActiveFurnitureForRestore();

            bool complete = true;
            toReconstruct.Sort((a,b)=>(a.Item2.workSurfaceSlots>0?0:1).CompareTo(b.Item2.workSurfaceSlots>0?0:1));
            BindLegacyJobs(data, toReconstruct.Select(pair => pair.Item1));
            // Aparatos apoyados en sockets pueden necesitar que su mueble anfitrión se reconstruya
            // más adelante en este mismo snapshot: se reintentan al final.
            var deferredSocketMounts = new List<System.Tuple<GridObject, string, int>>();
            // Reconstruir piezas resueltas
            foreach (var tuple in toReconstruct)
            {
                var entry = tuple.Item1;
                var furnSO = tuple.Item2;

                var gridObj = CreateFunctionalFurniture(furnSO);
                if (gridObj == null) complete = false;
                else
                {
                    gridObj.instanceID = !string.IsNullOrEmpty(entry.instanceID) ? entry.instanceID : System.Guid.NewGuid().ToString("N");
                    activeFurniture.Add(gridObj);
                    gridObj.Setup(furnSO, new Vector2Int(entry.gridX, entry.gridY), entry.rotationDegrees);
                    if (gridObj.AwaitingSurface && entry.surfaceSlot != -2)
                    {
                        var host=activeFurniture.Find(o=>o is KitchenWorkSurface&&o.instanceID==entry.surfaceHostID) as KitchenWorkSurface;
                        if (host != null && host.Mount(gridObj, entry.surfaceSlot)) { }
                        else if (!TryMountOnSocketHost(gridObj, entry.surfaceHostID, entry.surfaceSlot))
                        {
                            deferredSocketMounts.Add(System.Tuple.Create(gridObj, entry.surfaceHostID ?? "", entry.surfaceSlot));
                        }
                    }

                    if (gridObj is VillaDelChef.Restaurant.Table table && entry.isDirty)
                    {
                        table.MarkDirty();
                    }
                }
            }

            foreach (var deferred in deferredSocketMounts)
            {
                if (!TryMountOnSocketHost(deferred.Item1, deferred.Item2, deferred.Item3))
                {
                    EnsureCountertopSupport(deferred.Item1);
                }
            }
            // Auto-vincular sillas y mesas reconstruidas
            LinkAllTablesToAdjacentChairs();
            RefreshKitchenJoins();
            // El guardado puede ejecutarse antes del Start del mostrador recién creado.
            var counter = activeFurniture.OfType<VillaDelChef.Restaurant.DeliveryCounter>().FirstOrDefault();
            if (counter != null) counter.RestoreFromSave(data);
            if (complete)
            {
                data.placedFurniture = snapshot;
            }
            data.starterLayoutInitialized = true;
            snapshotCaptureBlocked = false;
            furnitureLayoutInitialized = true;
            VillaDelChef.Restaurant.Table.RestoreAllTablesFromSave(data);
            VillaDelChef.Restaurant.FurnitureSocketHost.RestoreAllSurfaceSlotsFromSave(data);
            EnsurePlayerOnFreeCellAfterRestore();
        }

        private void LinkAllTablesToAdjacentChairs()
        {
            if (activeFurniture == null) return;
            for (int i = 0; i < activeFurniture.Count; i++)
            {
                if (activeFurniture[i] is VillaDelChef.Restaurant.Table table && table != null && !table.IsBeingDestroyed)
                {
                    table.AutoDetectAdjacentChairs();
                }
            }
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
            KitchenRunContinuity.Clear();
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

            source = source.ToList();
            var usedHosts = new HashSet<string>(source.Where(e => e != null && !string.IsNullOrEmpty(e.surfaceHostID)).Select(e => e.surfaceHostID));
            var worktopCells = new HashSet<Vector2Int>();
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

                // Partidas guardadas con el mesón de preparación repetido en la misma casilla.
                if (entry.furnitureID == "kitchen_worktop" && !worktopCells.Add(new Vector2Int(entry.gridX, entry.gridY)) &&
                    !usedHosts.Contains(entry.instanceID ?? "")) continue;

                result.Add(entry);
            }
            return result;
        }

        private bool CountertopTarget(Vector2Int pos, out GridObject host, out int slot,
            out VillaDelChef.Restaurant.FurnitureSocketHost sockets, out string socketId)
        {
            host = null;
            slot = -1;
            sockets = null;
            socketId = null;
            var grid = GridManager.Instance;
            if (grid == null) return false;
            var cell = grid.GetCell(pos.x, pos.y);
            if (cell == null) return false;
            host = cell.occupyingObject;
            if (host == null || !host.isActiveAndEnabled || host == movingObject ||
                !grid.IsAreaUnlocked(host.gridPosition.x, host.gridPosition.y, host.CurrentSizeX, host.CurrentSizeY))
                return false;
            if (host is KitchenWorkSurface surface)
                return grid.IsAreaInAllowedZones(host.gridPosition.x, host.gridPosition.y, host.CurrentSizeX,
                    host.CurrentSizeY, selectedFurniture.allowedZones) && surface.FreeSlot(movingObject, out slot);
            sockets = host.GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>();
            return sockets != null && sockets.TryFindApplianceSlot(movingObject, out socketId);
        }

        private KitchenWorkSurface CreateSupport(Vector2Int pos,int rotation)
        {
            var support=Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");if(support==null)return null;
            var host=CreateFunctionalFurniture(support) as KitchenWorkSurface;if(host==null)return null;
            host.instanceID=System.Guid.NewGuid().ToString("N");activeFurniture.Add(host);host.Setup(support,pos,rotation);return host;
        }
        private bool TryPlaceCountertop()
        {
            if (!IsBuildModeAllowedInActiveScene()) return false;
            if(!CountertopTarget(currentHoverGrid,out var host,out int slot,out var sockets,out var socketId))return false;
            bool pending=movingObject==null&&HasPendingFurniture(selectedFurniture.furnitureID),purchase=movingObject==null&&!pending;
            if(purchase)
            {
                int level=Progression.ProgressionManager.Instance!=null?Progression.ProgressionManager.Instance.CurrentLevel:1;
                var economy = EconomyManager.Instance;
                if (level < selectedFurniture.unlockLevel || economy == null || !economy.HasCoins(selectedFurniture.cost) ||
                    !ConfirmFurniturePurchase(economy) || !economy.SpendCoins(selectedFurniture.cost)) return false;
            }
            var item=movingObject!=null?movingObject:CreateFunctionalFurniture(selectedFurniture);
            if(item==null){if(purchase)EconomyManager.Instance.AddCoins(selectedFurniture.cost, CoinSource.Reembolso);return false;}

            // Guardar estado previo para restaurar si falla el montaje al mover/recolocar.
            var prevSurfaceHost = item.SurfaceHost;
            int prevSurfaceSlot = item.SurfaceSlot;
            var prevSocketHost = item.SocketSurfaceHost;
            string prevSocketSlotId = item.SocketSurfaceSlotId;
            Vector2Int prevGridPos = item.gridPosition;
            int prevRotation = item.rotationDegrees;
            bool prevAwaitingSurface = item.AwaitingSurface;

            if(!activeFurniture.Contains(item))activeFurniture.Add(item);
            item.UnregisterFromGrid();if (item.SurfaceHost is var kitchenWorkSurfaceRef && kitchenWorkSurfaceRef != null) kitchenWorkSurfaceRef.Detach(item);item.AwaitingSurface=true;item.gameObject.SetActive(true);
            if(string.IsNullOrEmpty(item.instanceID))item.instanceID=System.Guid.NewGuid().ToString("N");
            item.Setup(selectedFurniture,host.gridPosition,currentRotation);
            bool mounted = host is KitchenWorkSurface surface ? surface.Mount(item, slot)
                : sockets.MountGridObject(item, socketId);
            if (!mounted)
            {
                if (purchase && EconomyManager.Instance != null) EconomyManager.Instance.AddCoins(selectedFurniture.cost, CoinSource.Reembolso);
                if (movingObject == null)
                {
                    activeFurniture.Remove(item);
                    DestroyBuildObject(item.gameObject);
                }
                else
                {
                    RestoreCountertopPreviousState(item, prevSurfaceHost, prevSurfaceSlot, prevSocketHost, prevSocketSlotId, prevGridPos, prevRotation, prevAwaitingSurface);
                    movingObject = null;
                    selectedFurniture = null;
                    restoreSupports.Clear();
                    if (ghostPreviewInstance != null)
                    {
                        DestroyBuildObject(ghostPreviewInstance);
                        ghostPreviewInstance = null;
                    }
                    if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null)
                        floatingTextManagerRef.ShowWarning("No se pudo colocar el aparato. Se restauró a su posición anterior.", item.transform.position + Vector3.up * 0.5f);
                }
                return false;
            }
            movingObject=null;if(pending)ConsumePendingFurniture(selectedFurniture.furnitureID);
            RefreshKitchenJoins();
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();if (purchase) Save.SaveManager.Instance?.RequestSaveSoon("compra_mueble_meson");GameEvents.TriggerFurniturePlaced(selectedFurniture,host.gridPosition);
            GameEvents.TriggerQuestProgressMade(QuestType.BuyFurniture,selectedFurniture.furnitureID,1);
            CancelSelection();if (UI.BuildUI.Instance is var buildUIRef && buildUIRef != null) buildUIRef.PopulateCatalog();return true;
        }
        // One-time recovery for old floor-standing microwaves and V3 countertop devices.
        // Bind their jobs to persistent instance IDs BEFORE changing coordinates.
        private void BindLegacyJobs(SaveData data, IEnumerable<PlacedFurnitureData> entries = null)
        {
            if(data?.placedFurniture==null)return;
            foreach (var entry in entries ?? data.placedFurniture)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.furnitureID)) continue;
                if(string.IsNullOrEmpty(entry.instanceID))entry.instanceID=System.Guid.NewGuid().ToString("N");
                if(data.applianceJobs!=null)foreach(var job in data.applianceJobs)if(string.IsNullOrEmpty(job.instanceID)&&job.gridX==entry.gridX&&job.gridY==entry.gridY)job.instanceID=entry.instanceID;
                if(data.craftingStations!=null)foreach(var job in data.craftingStations)if(string.IsNullOrEmpty(job.instanceID)&&job.gridX==entry.gridX&&job.gridY==entry.gridY)job.instanceID=entry.instanceID;
                if(data.activeCookingStations!=null)foreach(var job in data.activeCookingStations)if(string.IsNullOrEmpty(job.instanceID)&&job.gridX==entry.gridX&&job.gridY==entry.gridY)job.instanceID=entry.instanceID;
            }
        }
        private bool TryMountOnSocketHost(GridObject item, string hostInstanceID, int slotIndex)
        {
            if (item == null || string.IsNullOrEmpty(hostInstanceID) || activeFurniture == null) return false;

            foreach (var obj in activeFurniture)
            {
                if (obj == null || obj == item) continue;
                if (obj is KitchenWorkSurface) continue;
                if (!string.Equals(obj.instanceID, hostInstanceID, System.StringComparison.Ordinal)) continue;

                var socketHost = obj.GetComponent<VillaDelChef.Restaurant.FurnitureSocketHost>();
                if (socketHost == null) continue;

                string slotId = socketHost.GetSlotIdAt(slotIndex);
                if (string.IsNullOrEmpty(slotId) || socketHost.IsOccupied(slotId)) return false;
                return socketHost.MountGridObject(item, slotId);
            }
            return false;
        }

        public bool EnsureCountertopSupport(GridObject item)
        {
            if(item==null||item.SurfaceHost!=null||item.SocketSurfaceHost!=null||!KitchenModuleRules.IsCountertop(item.furnitureData))return true;
            var grid=GridManager.Instance;if(grid==null)return false;
            var host=KitchenWorkSurface.FindAt(activeFurniture,item.gridPosition,item,out int slot);
            if(host!=null)return host.Mount(item,slot);
            string id = item.furnitureData.furnitureID;
            if ((id == "station_procesador" || id == "station_molino" || id == "station_microondas")
                && item.gridPosition == KitchenLayoutPlan.PositionOf(id)
                && grid.IsAreaAvailable(item.gridPosition.x, item.gridPosition.y, 1, 1, item)
                && grid.IsAreaUnlocked(item.gridPosition.x, item.gridPosition.y, 1, 1))
            {
                var template = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
                if (template == null) return false;
                var data = CompactWorktop(template);
                host = CreateFunctionalFurniture(data) as KitchenWorkSurface;
                if (host == null) return false;
                item.UnregisterFromGrid();
                host.instanceID = CompactPrefix + System.Guid.NewGuid().ToString("N");
                activeFurniture.Add(host);
                host.Setup(data, item.gridPosition, 0);
                return host.Mount(item, 0);
            }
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
            RefreshKitchenJoins();
        }
        public void EnsureSceneFurnitureRegistered(bool applyGridPositions = true)
        {
            BindLegacyJobs((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null));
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
            var grill = kitchenObjects.OfType<VillaDelChef.Cooking.CookingStation>().FirstOrDefault(s => s.stationType == StationType.Parrilla);
            var counter = Object.FindAnyObjectByType<VillaDelChef.Restaurant.DeliveryCounter>();
            var mill = all.OfType<VillaDelChef.Crafting.CraftingStation>().FirstOrDefault(s => s.stationType == CraftingStationType.Molino);
            var proc = all.OfType<VillaDelChef.Crafting.CraftingStation>().FirstOrDefault(s => s.stationType == CraftingStationType.Procesador);
            var dough = all.OfType<VillaDelChef.Crafting.CraftingStation>().FirstOrDefault(s => s.stationType == CraftingStationType.MesaAmasado);
            var prepPosition = KitchenLayoutPlan.PositionOf("kitchen_worktop");
            var prep = kitchenObjects.OfType<KitchenWorkSurface>().FirstOrDefault(s =>
                s.gridPosition == prepPosition && s.furnitureData != null && s.furnitureData.furnitureID == "kitchen_worktop");

            var keep = new HashSet<GridObject>();
            if (sink != null) keep.Add(sink);
            if (fridge != null) keep.Add(fridge);
            if (stove != null) keep.Add(stove);
            if (grill != null) keep.Add(grill);
            if (counter != null) keep.Add(counter);
            if (mill != null) keep.Add(mill);
            if (proc != null) keep.Add(proc);
            if (dough != null) keep.Add(dough);
            if (prep != null)
            {
                keep.Add(prep);
                // La estación integrada comparte el GameObject del mesón.
                if (prep.PreparationStation != null) keep.Add(prep.PreparationStation);
            }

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
            PlaceStarterObject(null, "kitchen_worktop_compact", KitchenLayoutPlan.PositionOf("kitchen_worktop_compact"), 0);
            PlaceStarterObject(null, "station_horno_industrial", new Vector2Int(15, 1), 0);
            PlaceStarterObject(null, "kitchen_worktop", KitchenLayoutPlan.PositionOf("kitchen_worktop", 1), 0);

            // --- ZONA DE EMPLATADO / DESPACHO (Pared Sur, y = 1, x: 18..23) ---
            PlaceStarterObject(counter, "counter_delivery", new Vector2Int(20, 1), 0);

            // --- ZONA DE LAVADO (Pared Norte, y = 5, x: 8..12) ---
            PlaceStarterObject(sink, "station_fregadero", new Vector2Int(9, 5), 0);
            PlaceStarterObject(proc, "station_procesador", new Vector2Int(11, 5), 0);

            // --- ZONA DE PREPARACIÓN (Pared Norte, y = 5, x: 14..18) ---
            PlaceStarterObject(dough, "station_mesaamasado", new Vector2Int(14, 5), 0);
            PlaceStarterObject(prep, "kitchen_worktop", prepPosition, 0);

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
            RefreshKitchenJoins();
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

            foreach (var spec in DiningLayoutPlan.Tables)
            {
                var table = CreateFunctionalFurniture(tableSO) as VillaDelChef.Restaurant.Table;
                if (table == null) continue;
                activeFurniture.Add(table);
                table.name = $"Table_{spec.origin.x}_{spec.origin.y}";
                table.tableNumber = spec.tableNumber;
                table.Setup(tableSO, spec.origin, 0);
                foreach (var seat in DiningLayoutPlan.Chairs)
                {
                    if (seat.tableId != spec.id) continue;
                    var chair = CreateFunctionalFurniture(chairSO);
                    if (chair == null) continue;
                    activeFurniture.Add(chair);
                    chair.name = seat.id;
                    chair.Setup(chairSO, seat.cell, DiningLayoutPlan.RotationDegreesFor(seat.side));
                }
            }
        }

        private void MovePlayerToStarterSpawn()
        {
            var grid = GridManager.Instance;
            if (grid == null) return;
            GameObject player = (GameObject.Find("PlayerAvatar_Chef") is var gameObjectRef && gameObjectRef != null ? gameObjectRef : GameObject.Find("PlayerAvatar"));
            if (player == null)
            {
                var pc = VillaDelChef.Characters.PlayerController.Instance;
                if (pc != null) player = pc.gameObject;
            }
            if (player == null) return;
            Vector2Int cell = grid.WorldToGrid(player.transform.position);
            if (grid.IsInsideKitchen(cell.x, cell.y))
            {
                player.transform.position = KitchenLayoutPlan.PlayerSpawnWorld;
                Debug.Log("[BuildManager] Jugador reubicado al pasillo libre de la cocina inicial.");
            }
            if (grid.EnsureActorOnFreeCell(player.transform))
            {
                Debug.Log("[BuildManager] Jugador reubicado a la celda libre más cercana tras el layout inicial.");
            }
        }

        private static void EnsurePlayerOnFreeCellAfterRestore()
        {
            var grid = GridManager.Instance;
            if (grid == null) return;
            GameObject player = (GameObject.Find("PlayerAvatar_Chef") is var gameObjectRef && gameObjectRef != null ? gameObjectRef : GameObject.Find("PlayerAvatar"));
            if (player == null)
            {
                var pc = VillaDelChef.Characters.PlayerController.Instance;
                if (pc != null) player = pc.gameObject;
            }
            if (player != null && grid.EnsureActorOnFreeCell(player.transform))
            {
                Debug.Log("[BuildManager] Jugador reubicado a la celda libre más cercana tras restaurar mobiliario guardado.");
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
            ghostPreviewInstance.transform.localScale = selectedFurniture.prefab != null
                ? selectedFurniture.prefab.transform.localScale : Vector3.one;
            KitchenFurniturePresentation.EnsurePreview(ghostPreviewInstance,selectedFurniture,currentRotation);
        }

        /// <summary>
        /// Expone para pruebas EditMode la misma validación de rutas críticas que usa TryPlaceObject
        /// y el tinte del fantasma. Devuelve true si la huella indicada puede colocarse sin cortar rutas.
        /// </summary>
        public bool IsNavigationSafeForPlacement(int startX, int startY, int sizeX, int sizeY)
        {
            return ValidateNavigationSafety(startX, startY, sizeX, sizeY);
        }

        private bool ValidateNavigationSafety(int startX, int startY, int sizeX, int sizeY)
        {
            if (GridManager.Instance == null) return true;
            if (BlocksRestrictedPassage(startX, startY, sizeX, sizeY)) return false;

            // Referencia y componente transitable ANTES de bloquear el candidato: solo se
            // penalizan destinos que quedan aislados por esta colocación, no los ya aislados.
            Vector2Int connectivityProbe = FindConnectivityProbeCell(startX, startY, sizeX, sizeY);
            HashSet<Vector2Int> reachableBefore = connectivityProbe.x >= 0
                ? FloodFillWalkable(connectivityProbe)
                : null;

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

                // 5. Conectividad global: mesas, estaciones, puerta de cocina (13, 5..7)
                //    y entrada (14..17, 15) deben conservar su camino tras colocar.
                if (isSafe && reachableBefore != null)
                    isSafe = ValidateCriticalAnchors(startX, startY, sizeX, sizeY, connectivityProbe, reachableBefore);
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

        private static Vector2Int FindConnectivityProbeCell(int startX, int startY, int sizeX, int sizeY)
        {
            var grid = GridManager.Instance;
            if (grid == null) return new Vector2Int(-1, -1);

            var customerManager = VillaDelChef.Managers.CustomerManager.Instance;
            Vector2Int entrance = customerManager != null
                ? customerManager.entranceGridPos
                : new Vector2Int(16, 15);
            if (IsFreeProbeCell(grid, entrance, startX, startY, sizeX, sizeY)) return entrance;

            Vector2Int kitchen = FindKitchenProbeCell();
            if (kitchen.x >= 0 && IsFreeProbeCell(grid, kitchen, startX, startY, sizeX, sizeY)) return kitchen;

            for (int y = 0; y < grid.gridHeight; y++)
            {
                for (int x = 0; x < grid.gridWidth; x++)
                {
                    Vector2Int candidate = new Vector2Int(x, y);
                    if (IsFreeProbeCell(grid, candidate, startX, startY, sizeX, sizeY)) return candidate;
                }
            }
            return new Vector2Int(-1, -1);
        }

        private static bool IsFreeProbeCell(GridManager grid, Vector2Int cell, int startX, int startY, int sizeX, int sizeY)
        {
            if (grid == null) return false;
            if (cell.x >= startX && cell.x < startX + sizeX && cell.y >= startY && cell.y < startY + sizeY) return false;
            if (!grid.IsInsideGrid(cell.x, cell.y) || !grid.IsWalkable(cell.x, cell.y)) return false;
            GridCell gridCell = grid.GetCell(cell.x, cell.y);
            return gridCell == null || gridCell.occupyingObject == null;
        }

        private static HashSet<Vector2Int> FloodFillWalkable(Vector2Int start)
        {
            var reachable = new HashSet<Vector2Int>();
            var grid = GridManager.Instance;
            if (grid == null || !grid.IsInsideGrid(start.x, start.y) || !grid.IsWalkable(start.x, start.y))
                return reachable;

            Vector2Int[] directions =
            {
                new Vector2Int(0, 1),
                new Vector2Int(1, 0),
                new Vector2Int(0, -1),
                new Vector2Int(-1, 0)
            };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            reachable.Add(start);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                for (int i = 0; i < directions.Length; i++)
                {
                    Vector2Int next = current + directions[i];
                    if (reachable.Contains(next)) continue;
                    if (!grid.IsInsideGrid(next.x, next.y) || !grid.IsWalkable(next.x, next.y)) continue;
                    reachable.Add(next);
                    queue.Enqueue(next);
                }
            }
            return reachable;
        }

        private bool ValidateCriticalAnchors(int startX, int startY, int sizeX, int sizeY,
            Vector2Int connectivityProbe, HashSet<Vector2Int> reachableBefore)
        {
            var grid = GridManager.Instance;
            if (grid == null) return true;
            HashSet<Vector2Int> reachableAfter = FloodFillWalkable(connectivityProbe);

            // Mesas y estaciones funcionales: si su perímetro era alcanzable, debe seguir siéndolo.
            foreach (var obj in activeFurniture)
            {
                if (obj == null || obj.IsBeingDestroyed || !obj.gameObject.activeInHierarchy) continue;
                bool isTable = obj is VillaDelChef.Restaurant.Table;
                if (!isTable && !IsKitchenFunctional(obj)) continue;
                if (IsFootprintReachable(obj, reachableBefore) && !IsFootprintReachable(obj, reachableAfter))
                    return false;
            }

            // Puerta interior de la cocina (R15: x = 13, y = 5..7) y umbral interior (14..17, 15).
            for (int y = 5; y <= 7; y++)
            {
                if (!IsCriticalCellPreserved(new Vector2Int(13, y), reachableBefore, reachableAfter)) return false;
            }
            for (int x = 14; x <= 17; x++)
            {
                if (!IsCriticalCellPreserved(new Vector2Int(x, 15), reachableBefore, reachableAfter)) return false;
            }

            // La mesa que se coloca ahora también debe conservar acceso.
            if (selectedFurniture != null && selectedFurniture.category == FurnitureCategory.Mesa)
            {
                if (!IsPerimeterReachable(new Vector2Int(startX, startY), sizeX, sizeY, reachableAfter)) return false;
            }
            return true;
        }

        private static bool IsCriticalCellPreserved(Vector2Int cell, HashSet<Vector2Int> before, HashSet<Vector2Int> after)
        {
            var grid = GridManager.Instance;
            if (grid == null || !grid.IsInsideGrid(cell.x, cell.y)) return true;
            if (!grid.IsWalkable(cell.x, cell.y)) return true;
            if (!before.Contains(cell)) return true; // ya estaba inalcanzable: no lo causa esta colocación
            return after.Contains(cell);
        }

        private static bool IsFootprintReachable(GridObject obj, HashSet<Vector2Int> reachable)
        {
            if (obj == null || reachable == null) return false;
            return IsPerimeterReachable(obj.gridPosition,
                Mathf.Max(1, obj.CurrentSizeX),
                Mathf.Max(1, obj.CurrentSizeY),
                reachable);
        }

        private static bool IsPerimeterReachable(Vector2Int origin, int sizeX, int sizeY, HashSet<Vector2Int> reachable)
        {
            if (reachable == null) return false;
            for (int x = origin.x; x < origin.x + sizeX; x++)
            {
                if (reachable.Contains(new Vector2Int(x, origin.y - 1))) return true;
                if (reachable.Contains(new Vector2Int(x, origin.y + sizeY))) return true;
            }
            for (int y = origin.y; y < origin.y + sizeY; y++)
            {
                if (reachable.Contains(new Vector2Int(origin.x - 1, y))) return true;
                if (reachable.Contains(new Vector2Int(origin.x + sizeX, y))) return true;
            }
            return false;
        }

        /// <summary>
        /// True si el dibujo visible del fantasma (o el de un mueble vecino ya colocado)
        /// cubre el centro de una casilla lateral ajena: los muebles no deben estorbarse.
        /// </summary>
        private bool GhostWouldVisuallyCollide(Vector2Int origin, int sizeX, int sizeY)
        {
            var grid = GridManager.Instance;
            if (grid == null || ghostPreviewInstance == null) return false;
            if (!TryGetSpriteRendererBounds(ghostPreviewInstance, out Bounds ghostBounds)) return false;

            for (int y = origin.y; y < origin.y + sizeY; y++)
            {
                if (VisualCoversOccupiedCell(grid, ghostBounds, origin.x - 1, y)) return true;
                if (VisualCoversOccupiedCell(grid, ghostBounds, origin.x + sizeX, y)) return true;
            }

            foreach (var obj in activeFurniture)
            {
                if (obj == null || obj == movingObject || obj.IsBeingDestroyed || !obj.gameObject.activeInHierarchy) continue;
                if (obj.furnitureData != null && obj.furnitureData.category == FurnitureCategory.Piso) continue;
                // Solo los vecinos cercanos pueden tapar la huella del candidato.
                if (Mathf.Abs(obj.gridPosition.x - origin.x) > 6 || Mathf.Abs(obj.gridPosition.y - origin.y) > 6) continue;
                Bounds existingBounds = obj.GetVisibleWorldBounds();
                if (existingBounds.size.x <= 0.0001f && existingBounds.size.y <= 0.0001f) continue;
                if (FootprintCenterInsideBounds(grid, origin, sizeX, sizeY, existingBounds)) return true;
            }
            return false;
        }

        // Margen para no rechazar dibujos que apenas tocan el borde de la casilla vecina.
        private const float VisualInvasionMargin = 0.05f;

        private static bool VisualCoversOccupiedCell(GridManager grid, Bounds visualBounds, int x, int y)
        {
            if (!grid.IsInsideGrid(x, y)) return false;
            GridCell cell = grid.GetCell(x, y);
            if (cell == null || cell.occupyingObject == null) return false;
            Vector3 center = grid.GridToWorld(new Vector2Int(x, y), 1, 1);
            return ContainsWithMargin(visualBounds, center);
        }

        private static bool FootprintCenterInsideBounds(GridManager grid, Vector2Int origin, int sizeX, int sizeY, Bounds bounds)
        {
            for (int x = origin.x; x < origin.x + sizeX; x++)
            {
                for (int y = origin.y; y < origin.y + sizeY; y++)
                {
                    Vector3 center = grid.GridToWorld(new Vector2Int(x, y), 1, 1);
                    if (ContainsWithMargin(bounds, center)) return true;
                }
            }
            return false;
        }

        private static bool ContainsWithMargin(Bounds bounds, Vector3 point)
        {
            return point.x > bounds.min.x + VisualInvasionMargin
                && point.x < bounds.max.x - VisualInvasionMargin
                && point.y > bounds.min.y + VisualInvasionMargin
                && point.y < bounds.max.y - VisualInvasionMargin;
        }

        private static bool TryGetSpriteRendererBounds(GameObject root, out Bounds bounds)
        {
            bounds = root != null ? new Bounds(root.transform.position, Vector3.zero) : new Bounds(Vector3.zero, Vector3.zero);
            if (root == null) return false;

            bool hasBounds = false;
            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                if (!hasBounds)
                {
                    bounds = KitchenFurniturePresentation.DrawingBounds(sr);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(KitchenFurniturePresentation.DrawingBounds(sr));
                }
            }
            return hasBounds;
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
                int objSizeX = Mathf.Max(1, obj.CurrentSizeX);
                int objSizeY = Mathf.Max(1, obj.CurrentSizeY);
                bool overlaps = origin.x < obj.gridPosition.x + objSizeX &&
                                origin.x + sizeX > obj.gridPosition.x &&
                                origin.y < obj.gridPosition.y + objSizeY &&
                                origin.y + sizeY > obj.gridPosition.y;
                if (overlaps)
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
            if (obj.SurfaceHost != null || obj.SocketSurfaceHost != null) return false; // the worktop/table owns access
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

