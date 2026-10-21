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

        [Header("Runtime Furniture Tracking")]
        public List<GridObject> activeFurniture = new List<GridObject>();

        private GridObject movingObject = null;
        public GridObject MovingObject => movingObject;
        public bool HasSelection => selectedFurniture != null;
        public bool IsMovingExistingObject => movingObject != null;

        private Vector2Int currentHoverGrid;
        private bool isCurrentPosValid = false;
        public bool IsCurrentPosValid => isCurrentPosValid;

        private System.Collections.IEnumerator MigrateSurfacesNextFrame(){yield return null;EnsureAllCountertopSupports();}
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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
            if(obj is KitchenWorkSurface surface&&surface.HasMounted){UI.FloatingTextManager.Instance?.ShowWarning("Retira primero los aparatos del mesón",obj.transform.position+Vector3.up);return;}

            if (obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>()?.BlocksBuilding == true ||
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
                ghostPreviewInstance.GetComponent<KitchenFurniturePresentation>()?.PreviewSurface(host==null,supportSize,-offset);
                foreach(var renderer in ghostPreviewInstance.GetComponentsInChildren<SpriteRenderer>())renderer.color=isCurrentPosValid?new Color(0.2f,1,0.3f,0.65f):new Color(1,0.2f,0.2f,0.65f);
                return;
            }
            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.GridWidth : selectedFurniture.GridDepth;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.GridDepth : selectedFurniture.GridWidth;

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
            if(KitchenModuleRules.IsCountertop(selectedFurniture))return TryPlaceCountertop();

            int sizeX = (currentRotation % 180 == 0) ? selectedFurniture.GridWidth : selectedFurniture.GridDepth;
            int sizeY = (currentRotation % 180 == 0) ? selectedFurniture.GridDepth : selectedFurniture.GridWidth;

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
            if(obj is KitchenWorkSurface surface&&surface.HasMounted){UI.FloatingTextManager.Instance?.ShowWarning("Retira primero los aparatos del mesón",obj.transform.position+Vector3.up);return;}

            if (obj.GetComponent<VillaDelChef.Cooking.ApplianceWorkstation>()?.BlocksBuilding == true ||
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
                GetOrAddComponent<BoxCollider2D>(obj).isTrigger=false;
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
            if (data == null || !data.hasSavedFurnitureLayout || data.placedFurniture == null || data.placedFurniture.Count == 0)
            {
                // Snapshot vacío o inicial: asegurar que el mobiliario starter esté activo y registrado
                EnsureStarterRestaurantSetup();
                return;
            }

            // 3. Pre-validar si los muebles del snapshot se pueden resolver antes de destruir la escena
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
                    // Release active singleton ownership before constructing replacements.
                    // Destroy is deferred in Play, so the old counter would otherwise reject the new one.
                    obj.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(obj.gameObject);
                    else DestroyImmediate(obj.gameObject);
                }
            }
            activeFurniture.Clear();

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

            // Diversificación canónica de mesas de comedor (Garantizar 4 mesas distintas en UAT)
            var diningTables = activeFurniture.OfType<VillaDelChef.Restaurant.Table>()
                .Where(t => t != null && t.name.StartsWith("Table_", System.StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.transform.position.y)
                .ThenBy(t => t.transform.position.x)
                .Take(4).ToArray();
            if (diningTables.Length >= 4)
            {
                var tSO1 = Resources.Load<FurnitureSO>("Furniture/table_wood");
                var tSO2 = Resources.Load<FurnitureSO>("Furniture/table_round_wood") ?? tSO1;
                var tSO3 = Resources.Load<FurnitureSO>("Furniture/table_bistro_small") ?? tSO1;
                var tSO4 = Resources.Load<FurnitureSO>("Furniture/table_dining_white") ?? tSO1;
                FurnitureSO[] dSOs = { tSO1, tSO2, tSO3, tSO4 };
                for (int i = 0; i < 4; i++)
                {
                    if (dSOs[i] != null)
                    {
                        diningTables[i].furnitureData = dSOs[i];
                        var sr = diningTables[i].GetComponent<SpriteRenderer>();
                        if (sr != null) sr.sprite = dSOs[i].spriteFront ?? dSOs[i].shopIcon;
                    }
                }
            }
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
        public void EnsureSceneFurnitureRegistered()
        {
            BindLegacyJobs(SaveManager.Instance?.CurrentSave);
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
                    obj.UpdateWorldPosition();obj.ApplyRotationVisuals(obj.rotationDegrees);
                    obj.RegisterWithGrid();KitchenFurniturePresentation.Ensure(obj);
                    activeFurniture.Add(obj);
                }
            }
        }

        public void EnsureStarterRestaurantSetup()
        {
            EnsureSceneFurnitureRegistered();

            bool hasTables = activeFurniture.Exists(f => f is VillaDelChef.Restaurant.Table);
            bool hasKitchen = activeFurniture.Exists(f => f is VillaDelChef.Cooking.CookingStation);

            if (!hasTables || !hasKitchen)
            {
                var tableSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
                var chairSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");
                var stoveSO = Resources.Load<FurnitureSO>("Furniture/stove_01") ?? Resources.Load<FurnitureSO>("Furniture/station_cocina");
                var grillSO = Resources.Load<FurnitureSO>("Furniture/grill_01") ?? Resources.Load<FurnitureSO>("Furniture/station_parrilla");
                var ovenSO = Resources.Load<FurnitureSO>("Furniture/station_horno");
                var counterSO = Resources.Load<FurnitureSO>("Furniture/counter_delivery");

                if (!hasTables && tableSO != null && chairSO != null)
                {
                    var tableRoundSO = Resources.Load<FurnitureSO>("Furniture/table_round_wood") ?? tableSO;
                    var tableBistroSO = Resources.Load<FurnitureSO>("Furniture/table_bistro_small") ?? tableSO;
                    var tableWhiteSO = Resources.Load<FurnitureSO>("Furniture/table_dining_white") ?? tableSO;
                    FurnitureSO[] starterTableSOs = new FurnitureSO[] { tableSO, tableRoundSO, tableBistroSO, tableWhiteSO };

                    Vector2Int[] tablePositions = new Vector2Int[]
                    {
                        new Vector2Int(10, 8),
                        new Vector2Int(18, 8),
                        new Vector2Int(10, 12),
                        new Vector2Int(18, 12)
                    };

                    for (int tIdx = 0; tIdx < tablePositions.Length; tIdx++)
                    {
                        var pos = tablePositions[tIdx];
                        var so = starterTableSOs[tIdx % starterTableSOs.Length];
                        var tbl = CreateFunctionalFurniture(so);
                        if (tbl != null)
                        {
                            tbl.gameObject.name = $"Table_{pos.x}_{pos.y}";
                            activeFurniture.Add(tbl);
                            tbl.Setup(so, pos, 0);
                            var sr = tbl.GetComponent<SpriteRenderer>();
                            if (sr != null && so.shopIcon != null) sr.sprite = so.shopIcon;
                        }

                        // Sillas adyacentes a cada mesa
                        var chL = CreateFunctionalFurniture(chairSO);
                        if (chL != null)
                        {
                            activeFurniture.Add(chL);
                            chL.Setup(chairSO, new Vector2Int(pos.x - 1, pos.y), 90);
                        }
                        var chR = CreateFunctionalFurniture(chairSO);
                        if (chR != null)
                        {
                            activeFurniture.Add(chR);
                            chR.Setup(chairSO, new Vector2Int(pos.x + 2, pos.y), 270);
                        }
                    }
                }

                if (!hasKitchen)
                {
                    var sinkSO = Resources.Load<FurnitureSO>("Furniture/station_fregadero");
                    var fridgeSO = Resources.Load<FurnitureSO>("Furniture/station_refrigerador");
                    var prepSO = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");

                    if (fridgeSO != null)
                    {
                        var fr = CreateFunctionalFurniture(fridgeSO);
                        if (fr != null) { fr.gameObject.name = "Refrigerador"; activeFurniture.Add(fr); fr.Setup(fridgeSO, new Vector2Int(9, 2), 0); }
                    }
                    if (sinkSO != null)
                    {
                        var sk = CreateFunctionalFurniture(sinkSO);
                        if (sk != null) { sk.gameObject.name = "Fregadero"; activeFurniture.Add(sk); sk.Setup(sinkSO, new Vector2Int(12, 2), 0); }
                    }
                    if (stoveSO != null)
                    {
                        var st = CreateFunctionalFurniture(stoveSO);
                        if (st != null) { st.gameObject.name = "Cocina a Gas"; activeFurniture.Add(st); st.Setup(stoveSO, new Vector2Int(15, 2), 0); }
                    }
                    if (grillSO != null)
                    {
                        var gr = CreateFunctionalFurniture(grillSO);
                        if (gr != null) { gr.gameObject.name = "Parrilla de Hierro"; activeFurniture.Add(gr); gr.Setup(grillSO, new Vector2Int(18, 2), 0); }
                    }
                    if (ovenSO != null)
                    {
                        var ov = CreateFunctionalFurniture(ovenSO);
                        if (ov != null) { ov.gameObject.name = "Horno"; activeFurniture.Add(ov); ov.Setup(ovenSO, new Vector2Int(21, 2), 0); }
                    }
                    if (prepSO != null)
                    {
                        var pr = CreateFunctionalFurniture(prepSO);
                        if (pr != null) { pr.gameObject.name = "Mesa de Preparacion"; activeFurniture.Add(pr); pr.Setup(prepSO, new Vector2Int(15, 4), 0); }
                    }
                    if (counterSO != null)
                    {
                        var cnt = CreateFunctionalFurniture(counterSO);
                        if (cnt != null) { cnt.gameObject.name = "Mesa de Entrega"; activeFurniture.Add(cnt); cnt.Setup(counterSO, new Vector2Int(15, 6), 0); }
                    }
                }
            }

            // New restaurants receive the compact plan. Existing saved layouts keep their positions.
            if(Save.SaveManager.Instance?.CurrentSave?.hasSavedFurnitureLayout!=true)
            {
                if(!KitchenLayoutPlan.TryArrange(activeFurniture,out string layoutMessage))Debug.LogWarning(layoutMessage);
            }
            foreach (var obj in activeFurniture)
            {
                if (obj is VillaDelChef.Restaurant.Table t)
                {
                    t.AutoDetectAdjacentChairs();
                }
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
            KitchenFurniturePresentation.EnsurePreview(ghostPreviewInstance,selectedFurniture,currentRotation);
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


