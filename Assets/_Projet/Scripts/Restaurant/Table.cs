using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Interaction;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    public enum TableState
    {
        Available,
        Reserved,
        Occupied,
        WaitingFood,
        Eating,
        Dirty,
        Cleaning
    }

    public enum TableSlotServingState
    {
        Empty = 0,
        Served = 1,
        EmptyDirty = 2
    }

    [System.Serializable]
    public class TableSurfaceSlot
    {
        public int slotIndex;
        public string slotId; // "West", "East", "North", "South", "N1".."N3", "S1".."S3"
        public Vector3 localOffset;
        public int sortingOffset;
        public Chair boundChair;
        public DishInstance placedDish;
        public GameObject placeSettingVisual;
        public TableSlotServingState servingState = TableSlotServingState.Empty;
        public string servedRecipeID = "";
        public string servedDressingID = "";
        public float servedHeatLevel = 1f;

        public bool IsOccupied => placedDish != null || servingState != TableSlotServingState.Empty;
    }

    public class Table : GridObject, IInteractable
    {
        public Table()
        {
            overrideSizeX = 2;
            overrideSizeY = 2;
        }

        private float tablePlayerFocusUntilTime = 0f;
        public bool HasPlayerFocus => (Time.time < tablePlayerFocusUntilTime) || (currentCustomer != null && currentCustomer.HasPlayerFocus);

        public void SetPlayerFocus(float duration = 20f)
        {
            float targetTime = Time.time + duration;
            if (tablePlayerFocusUntilTime >= targetTime) return;
            tablePlayerFocusUntilTime = targetTime;
            if (currentCustomer != null)
            {
                currentCustomer.SetPlayerFocus(duration);
            }
            if (currentParty != null && currentParty.members != null)
            {
                foreach (var member in currentParty.members)
                {
                    if (member != null) member.SetPlayerFocus(duration);
                }
            }
            VillaDelChef.Workers.WorkerController.NotifyPlayerAttending(currentCustomer, this);
        }

        public void ClearPlayerFocus()
        {
            if (tablePlayerFocusUntilTime <= 0f) return;
            tablePlayerFocusUntilTime = 0f;
            if (currentCustomer != null)
            {
                currentCustomer.ClearPlayerFocus();
            }
            if (currentParty != null && currentParty.members != null)
            {
                foreach (var member in currentParty.members)
                {
                    if (member != null) member.ClearPlayerFocus();
                }
            }
        }

        public string InteractionPrompt => (tableState == TableState.Dirty || needsCleaning) ? "Mesa Sucia (toca para limpiar)" : (HasPendingOrderToTake ? "Tomar Orden (toca para anotar)" : "Mesa del Restaurante");
        public bool CanInteract => true;
        public void Interact()
        {
            // Directiva expresa del usuario: al presionar a la mesa o cliente, el usuario está atendiéndolo.
            SetPlayerFocus(20f);

            if (tableState == TableState.Dirty || needsCleaning)
            {
                FinishCleaning();
                VillaDelChef.UI.FloatingTextManager.Instance?.Show("✨ ¡Mesa limpia!", transform.position + Vector3.up * 0.5f, Color.green);
                VillaDelChef.Managers.AudioManager.Instance?.PlayCoin();
            }
            else if (HasPendingOrderToTake)
            {
                TakePendingOrderManual();
            }
            else if (HasUnservedOrders())
            {
                KitchenActor.DefaultActor?.RequestServeTable(this);
            }
        }

        [Header("Chairs & Capacity")]
        public List<Chair> chairs = new List<Chair>();

        /// <summary>
        /// Capacidad máxima de comensales que puede admitir esta mesa según su tamaño y configuración.
        /// El tamaño de la mesa en la grilla define la cantidad máxima de personas / sillas asociables:
        /// - 1x1 (Mesa Bistró pequeña): 1 a 2 comensales.
        /// - 2x2 (Mesa estándar de comedor / redonda / terraza): hasta 4 comensales.
        /// - 3x2 / 4x2 (Mesas largas de banquete): 6 a 8 comensales.
        /// </summary>
        public int Capacity
        {
            get
            {
                if (furnitureData != null && furnitureData.maxDinersCapacity > 0)
                {
                    return furnitureData.maxDinersCapacity;
                }
                // Fallback automático derivado de dimensiones físicas en la grilla
                int w = CurrentSizeX;
                int h = CurrentSizeY;
                if (w <= 1 && h <= 1) return 2;
                // 2x2 -> 4; 3x2 -> 6; 4x2 -> 8 (una silla por casilla útil de superficie).
                return Mathf.Max(2, w * h);
            }
        }

        [Header("Sims Surface Rig System")]
        public List<TableSurfaceSlot> surfaceSlots = new List<TableSurfaceSlot>();
        public List<DishInstance> placedDishes = new List<DishInstance>();
        private static Sprite cachedPlacematSprite;
        private static Sprite cachedDirtySprite;
        private static Sprite cachedIndividualGreda;
        private static Sprite cachedIndividualElqui;
        private static Sprite cachedPlatoLoza;
        private static Sprite cachedVasoAgua;
        private static Sprite cachedPaneraAmasado;
        private static Sprite cachedCubiertos;

        private const string ServingResourcePrefix = "Furniture/Serving/";
        private const string ServingVisualsRootName = "TableServingVisuals";
        private const string PaneraChildName = "Panera_Center";
        private GameObject paneraVisual;
        private bool hasRestoredServingFromSave;

        public bool UsesElquiIndividual()
        {
            if (furnitureData != null && !string.IsNullOrEmpty(furnitureData.furnitureID) &&
                furnitureData.furnitureID.IndexOf("dining_white", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            if (gameObject != null &&
                (gameObject.name.IndexOf("dining_white", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 gameObject.name.IndexOf("white", System.StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null &&
                sr.sprite.name.IndexOf("dining_white", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            return false;
        }

        private float GetTableSurfaceHeightOffset(out float pieceScale, out float scaleX, out float scaleY, out Vector3 visualCenter, out int hostSortingOrder, out int hostSortingLayerID)
        {
            int w = CurrentSizeX;
            int h = CurrentSizeY;
            bool isSmall1x1 = (w <= 1 && h <= 1);
            float baseH = UsesElquiIndividual() ? 0.484375f : 0.25f;
            pieceScale = isSmall1x1 ? 0.5f : 1.0f;

            float refW = isSmall1x1 ? 1.0f : Mathf.Max(2.0f, (float)w);
            float refH = isSmall1x1 ? 1.0f : 2.0f;

            bool hasVisual = KitchenSurfaceAnchor.TryResolveHostVisual(
                transform,
                allowPresentationRefresh: false,
                out Bounds visualBounds,
                out hostSortingOrder,
                out hostSortingLayerID);

            if (hasVisual && visualBounds.size.x > 0.05f && visualBounds.size.y > 0.05f)
            {
                visualCenter = visualBounds.center;
                scaleX = visualBounds.size.x / refW;
                scaleY = visualBounds.size.y / refH;
            }
            else
            {
                visualCenter = transform.position;
                scaleX = 1f;
                scaleY = 1f;
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                hostSortingOrder = sr != null ? sr.sortingOrder : 10;
                hostSortingLayerID = sr != null ? sr.sortingLayerID : 0;
            }

            return (isSmall1x1 ? baseH * 0.5f : baseH) * scaleY;
        }

        private List<FurnitureSocket> BuildCanonicalTableSocketDefinitions(out float heightH, out float pieceScale, out float scaleX, out float scaleY, out Vector3 visualCenter, out int hostSortingOrder, out int hostSortingLayerID)
        {
            heightH = GetTableSurfaceHeightOffset(out pieceScale, out scaleX, out scaleY, out visualCenter, out hostSortingOrder, out hostSortingLayerID);
            int w = CurrentSizeX;
            int h = CurrentSizeY;
            var defs = new List<FurnitureSocket>();

            if (w <= 1 && h <= 1)
            {
                float dy = 0.0625f * scaleY;
                defs.Add(new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-0.25f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+0.25f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("North", SocketKind.Cubierta, new Vector2(0f, heightH + dy), 4));
                defs.Add(new FurnitureSocket("South", SocketKind.Cubierta, new Vector2(0f, heightH - dy), 4));
            }
            else if (w == 3)
            {
                float dy = 0.125f * scaleY;
                defs.Add(new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-1.0f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+1.0f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("N1", SocketKind.Cubierta, new Vector2(-0.25f * scaleX, heightH + dy), 4));
                defs.Add(new FurnitureSocket("N2", SocketKind.Cubierta, new Vector2(+0.25f * scaleX, heightH + dy), 4));
                defs.Add(new FurnitureSocket("S1", SocketKind.Cubierta, new Vector2(-0.25f * scaleX, heightH - dy), 4));
                defs.Add(new FurnitureSocket("S2", SocketKind.Cubierta, new Vector2(+0.25f * scaleX, heightH - dy), 4));
            }
            else if (w >= 4)
            {
                float dy = 0.125f * scaleY;
                defs.Add(new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-1.5f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+1.5f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("N1", SocketKind.Cubierta, new Vector2(-0.5f * scaleX, heightH + dy), 4));
                defs.Add(new FurnitureSocket("N2", SocketKind.Cubierta, new Vector2(0f, heightH + dy), 4));
                defs.Add(new FurnitureSocket("N3", SocketKind.Cubierta, new Vector2(+0.5f * scaleX, heightH + dy), 4));
                defs.Add(new FurnitureSocket("S1", SocketKind.Cubierta, new Vector2(-0.5f * scaleX, heightH - dy), 4));
                defs.Add(new FurnitureSocket("S2", SocketKind.Cubierta, new Vector2(0f, heightH - dy), 4));
                defs.Add(new FurnitureSocket("S3", SocketKind.Cubierta, new Vector2(+0.5f * scaleX, heightH - dy), 4));
            }
            else
            {
                // 2x2 standard dining table (table_wood, table_dining_white, etc.)
                float dy = 0.125f * scaleY;
                defs.Add(new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-0.5f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+0.5f * scaleX, heightH), 4));
                defs.Add(new FurnitureSocket("North", SocketKind.Cubierta, new Vector2(0f, heightH + dy), 4));
                defs.Add(new FurnitureSocket("South", SocketKind.Cubierta, new Vector2(0f, heightH - dy), 4));
            }

            return defs;
        }

        public void SyncTableSocketsAndSlots()
        {
            if (surfaceSlots == null) surfaceSlots = new List<TableSurfaceSlot>();

            var defs = BuildCanonicalTableSocketDefinitions(
                out float heightH, out _, out _, out _, out Vector3 visualCenter, out _, out _);

            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
            if (socketHost == null)
            {
                socketHost = gameObject.AddComponent<FurnitureSocketHost>();
            }
            socketHost.sockets = defs;
            socketHost.EnsureSockets(allowPresentationRefresh: false);

            var existingById = new Dictionary<string, TableSurfaceSlot>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < surfaceSlots.Count; i++)
            {
                var s = surfaceSlots[i];
                if (s != null && !string.IsNullOrEmpty(s.slotId) && !existingById.ContainsKey(s.slotId))
                {
                    existingById[s.slotId] = s;
                }
            }

            var updated = new List<TableSurfaceSlot>(defs.Count);
            for (int i = 0; i < defs.Count; i++)
            {
                var def = defs[i];
                Transform socketTr = socketHost.GetSocket(def.id);
                Vector3 worldP = socketTr != null
                    ? socketTr.position
                    : new Vector3(visualCenter.x + def.localPos.x, visualCenter.y + def.localPos.y, transform.position.z);
                Vector3 localOffset = transform.InverseTransformPoint(worldP);
                localOffset.z = 0f;

                if (existingById.TryGetValue(def.id, out TableSurfaceSlot existing))
                {
                    existing.slotIndex = i;
                    existing.slotId = def.id;
                    existing.localOffset = localOffset;
                    existing.sortingOffset = def.sortingOffset;
                    updated.Add(existing);
                }
                else
                {
                    updated.Add(new TableSurfaceSlot
                    {
                        slotIndex = i,
                        slotId = def.id,
                        localOffset = localOffset,
                        sortingOffset = def.sortingOffset
                    });
                }
            }

            surfaceSlots = updated;
            RebindChairsToSlots();
        }

        public void EnsureSurfaceSlots()
        {
            SyncTableSocketsAndSlots();
        }

        public void RebindChairsToSlots()
        {
            if (surfaceSlots == null || surfaceSlots.Count == 0)
            {
                EnsureSurfaceSlots();
                return;
            }

            if (chairs.Count == 0)
            {
                var sceneChairs = GetComponentsInChildren<Chair>();
                foreach (var sc in sceneChairs)
                {
                    if (sc != null && !chairs.Contains(sc))
                    {
                        chairs.Add(sc);
                        sc.attachedTable = this;
                    }
                }
            }

            foreach (var slot in surfaceSlots)
            {
                slot.boundChair = null;
            }

            foreach (var chair in chairs)
            {
                if (chair == null) continue;
                Vector3 diff = chair.transform.position - transform.position;
                TableSurfaceSlot bestSlot = null;

                if (diff.y < -0.3f && Mathf.Abs(diff.x) < Mathf.Max(0.8f, CurrentSizeX * 0.5f))
                {
                    bestSlot = FindClosestFreeSlotWithPrefix(chair.transform.position, "S");
                }
                else if (diff.y > 0.3f && Mathf.Abs(diff.x) < Mathf.Max(0.8f, CurrentSizeX * 0.5f))
                {
                    bestSlot = FindClosestFreeSlotWithPrefix(chair.transform.position, "N");
                }
                else if (diff.x < -0.3f)
                {
                    bestSlot = surfaceSlots.Find(s => s.slotId == "West" && s.boundChair == null);
                }
                else if (diff.x > 0.3f)
                {
                    bestSlot = surfaceSlots.Find(s => s.slotId == "East" && s.boundChair == null);
                }

                if (bestSlot == null)
                {
                    bestSlot = FindClosestFreeSlotWithPrefix(chair.transform.position, "");
                }

                if (bestSlot != null)
                {
                    bestSlot.boundChair = chair;
                }
            }
        }

        private TableSurfaceSlot FindClosestFreeSlotWithPrefix(Vector3 chairWorldPos, string prefix)
        {
            TableSurfaceSlot best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < surfaceSlots.Count; i++)
            {
                var s = surfaceSlots[i];
                if (s == null || s.boundChair != null || s.slotId == "Center") continue;
                if (!string.IsNullOrEmpty(prefix) && !s.slotId.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) continue;
                Vector3 worldPos = transform.TransformPoint(s.localOffset);
                float d = Vector2.Distance(worldPos, chairWorldPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = s;
                }
            }
            return best;
        }

        public TableSurfaceSlot FindSlotForCustomer(CustomerController customer)
        {
            EnsureSurfaceSlots();
            if (customer != null)
            {
                if (customer.assignedChair != null)
                {
                    var match = surfaceSlots.Find(s => s.boundChair == customer.assignedChair && !s.IsOccupied);
                    if (match != null) return match;
                }

                TableSurfaceSlot closest = null;
                float minDist = float.MaxValue;
                foreach (var s in surfaceSlots)
                {
                    if (s.IsOccupied || s.slotId == "Center") continue;
                    Vector3 worldSlotPos = transform.TransformPoint(s.localOffset);
                    float d = Vector3.Distance(worldSlotPos, customer.transform.position);
                    if (d < minDist)
                    {
                        minDist = d;
                        closest = s;
                    }
                }
                if (closest != null) return closest;
            }

            var freeSlot = surfaceSlots.Find(s => !s.IsOccupied && s.slotId != "Center");
            return freeSlot;
        }

        private void Start()
        {
            if (!gameObject.name.StartsWith("Table_", System.StringComparison.OrdinalIgnoreCase))
            {
                gameObject.name = $"Table_{gridPosition.x}_{gridPosition.y}";
            }
            EnsureSurfaceSlots();
            AutoDetectAdjacentChairs();
            EnsureNumberDisplay();
            TryRestoreServingFromSaveManager();
        }

        public override void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            base.Setup(data, pos, rotation);
            if (!gameObject.name.StartsWith("Table_", System.StringComparison.OrdinalIgnoreCase))
            {
                gameObject.name = $"Table_{pos.x}_{pos.y}";
            }
            EnsureSurfaceSlots();
            AutoDetectAdjacentChairs();
            EnsureNumberDisplay();
        }

        public bool RegisterChair(Chair chair)
        {
            if (chair == null) return false;
            if (chairs.Contains(chair)) return true;
            if (chairs.Count >= Capacity) return false;

            chairs.Add(chair);
            chair.attachedTable = this;
            chair.UpdateChairFacing(this);
            RebindChairsToSlots();
            return true;
        }

        public void UnregisterChair(Chair chair, bool reparent = true)
        {
            if (chair == null) return;
            if (chairs.Contains(chair))
            {
                chairs.Remove(chair);
                if (chair.attachedTable == this) chair.attachedTable = null;
                RebindChairsToSlots();

                // NUNCA intentar reparentar si la silla o la mesa están siendo destruidas, o si la escena se está descargando
                if (reparent && !chair.IsBeingDestroyed && !this.IsBeingDestroyed && chair.gameObject != null && chair.gameObject.scene.isLoaded)
                {
                    if (chair.transform != null && chair.transform.parent == transform)
                    {
                        chair.transform.SetParent(transform.parent, true);
                    }
                }
            }
        }

        public void UnlinkAllChairs(bool reparent = true)
        {
            foreach (var chair in chairs)
            {
                if (chair != null)
                {
                    if (chair.attachedTable == this)
                    {
                        chair.attachedTable = null;
                    }

                    // NUNCA intentar reparentar si la silla o la mesa están siendo destruidas, o si la escena se está descargando
                    if (reparent && !chair.IsBeingDestroyed && !this.IsBeingDestroyed && chair.gameObject != null && chair.gameObject.scene.isLoaded)
                    {
                        if (chair.transform != null && chair.transform.parent == transform)
                        {
                            chair.transform.SetParent(transform.parent, true);
                        }
                    }
                }
            }
            chairs.Clear();
            RebindChairsToSlots();
        }

        /// <summary>
        /// Escanea el perímetro contiguo a la mesa en el GridManager para vincular sillas adyacentes
        /// automáticamente hasta alcanzar la capacidad máxima (Capacity) de la mesa.
        /// </summary>
        public void AutoDetectAdjacentChairs()
        {
            if (GridManager.Instance == null) return;

            chairs.RemoveAll(c => c == null);

            int startX = gridPosition.x;
            int startY = gridPosition.y;
            int width = CurrentSizeX;
            int height = CurrentSizeY;

            // Revisar todo el perímetro exterior (1 casilla de distancia alrededor de la mesa)
            for (int x = startX - 1; x <= startX + width; x++)
            {
                for (int y = startY - 1; y <= startY + height; y++)
                {
                    // Saltar celdas interiores ocupadas por la propia mesa
                    if (x >= startX && x < startX + width && y >= startY && y < startY + height)
                        continue;

                    if (chairs.Count >= Capacity) return;

                    var cell = GridManager.Instance.GetCell(x, y);
                    if (cell != null && cell.occupyingObject is Chair chair)
                    {
                        if (chair.attachedTable == null || chair.attachedTable == this)
                        {
                            RegisterChair(chair);
                        }
                    }
                }
            }
        }

        [Header("Plates Spot")]
        public Transform dishSpot;

        [Header("Visual Feedback")]
        public GameObject dirtyIndicator;

        [Header("State")]
        public TableState tableState = TableState.Available;
        public CustomerController currentCustomer;
        public bool isReserved = false;
        public bool isCleaningReserved = false;
        public bool isOrderTakingReserved = false;
        public int tableNumber = 0;
        public RecipeSO currentOrder;
        public RecipeSO tableCoordinatedDish;
        public DishInstance servedDish;
        public bool needsCleaning = false;

        public bool HasPendingOrderToTake
        {
            get
            {
                if (currentParty != null && currentParty.members != null)
                {
                    foreach (var member in currentParty.members)
                    {
                        if (member != null && member.currentState == CustomerState.WaitingForOrderTaking)
                            return true;
                    }
                }
                return currentCustomer != null && currentCustomer.currentState == CustomerState.WaitingForOrderTaking;
            }
        }

        public CustomerController GetCustomerWaitingForOrderTaking()
        {
            if (currentParty != null && currentParty.members != null)
            {
                foreach (var member in currentParty.members)
                {
                    if (member != null && member.currentState == CustomerState.WaitingForOrderTaking)
                        return member;
                }
            }
            if (currentCustomer != null && currentCustomer.currentState == CustomerState.WaitingForOrderTaking)
            {
                return currentCustomer;
            }
            return null;
        }

        public bool TakePendingOrderManual()
        {
            SetPlayerFocus(20f);
            CustomerController cust = GetCustomerWaitingForOrderTaking();
            if (cust != null)
            {
                cust.SetPlayerFocus(20f);
                return cust.ConfirmOrderTaken(null);
            }
            return false;
        }

        public void SetTableNumber(int number)
        {
            tableNumber = number;
            EnsureNumberDisplay();
            var display = GetComponent<TableNumberDisplay>();
            if (display != null)
            {
                display.RefreshNumber(number);
            }
        }

        public void EnsureNumberDisplay()
        {
            if (GetComponent<TableNumberDisplay>() == null)
            {
                gameObject.AddComponent<TableNumberDisplay>();
            }
        }

        public bool HasAvailableChair()
        {
            if (isReserved || needsCleaning || isCleaningReserved || tableState != TableState.Available) return false;

            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied)
                {
                    return true;
                }
            }
            return false;
        }

        public Chair GetFirstAvailableChair()
        {
            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied)
                {
                    return chair;
                }
            }
            return null;
        }

        [Header("Party Reservation")]
        public CustomerPartyController currentParty;

        public bool CanAccommodateParty(int partySize)
        {
            if (isReserved || needsCleaning || isCleaningReserved || tableState != TableState.Available) return false;
            if (partySize > Capacity) return false;

            int availableChairs = 0;
            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied) availableChairs++;
            }
            return availableChairs >= partySize;
        }

        public List<Chair> ReserveForParty(CustomerPartyController party, int partySize)
        {
            List<Chair> reserved = new List<Chair>();
            if (party == null || !CanAccommodateParty(partySize)) return reserved;

            currentParty = party;
            isReserved = true;
            tableState = TableState.Reserved;
            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied && reserved.Count < partySize)
                {
                    chair.SetOccupied(true);
                    reserved.Add(chair);
                }
            }
            return reserved;
        }

        public void CancelPartyReservation(CustomerPartyController party)
        {
            if (currentParty == party)
            {
                if (party != null && party.members != null)
                {
                    pendingDinerOrders.RemoveAll(order => order.customer != null && party.members.Contains(order.customer));
                }
                currentParty = null;
                isReserved = false;
                foreach (var chair in chairs)
                {
                    if (chair != null) chair.SetOccupied(false);
                }
                currentOrder = pendingDinerOrders.Find(order => !order.isServed)?.recipe;
                tableCoordinatedDish = null;
                if (tableState != TableState.Dirty && tableState != TableState.Cleaning && !needsCleaning)
                {
                    tableState = pendingDinerOrders.Exists(order => !order.isServed) ? TableState.WaitingFood : TableState.Available;
                }
            }
        }

        public void ReserveForCustomer(CustomerController customer)
        {
            currentCustomer = customer;
            isReserved = true;
            tableState = TableState.Reserved;
        }

        /// <summary>
        /// Cancela la reserva de mesa realizada por un comensal (por ejemplo por fallo de pathfinding o salida prematura).
        /// Garantiza liberación atómica de silla y estado Available sin afectar mesas sucias o en proceso de limpieza.
        /// </summary>
        public void CancelCustomerReservation(CustomerController customer)
        {
            RemoveDinerOrder(customer);
            // REGLA CRÍTICA FASE 7.0.2: Si la mesa está sucia o en limpieza, NUNCA convertirla a Available accidentalmente
            if (tableState == TableState.Dirty || tableState == TableState.Cleaning || needsCleaning)
            {
                if (currentCustomer == customer)
                {
                    currentCustomer = null;
                }
                return;
            }

            if (currentCustomer == null || currentCustomer == customer)
            {
                currentCustomer = null;
                isReserved = false;
                tableState = TableState.Available;
                currentOrder = null;
                tableCoordinatedDish = null;
                needsCleaning = false;
                isCleaningReserved = false;

                foreach (var chair in chairs)
                {
                    if (chair != null) chair.SetOccupied(false);
                }
            }
        }

        public void CustomerSeated(CustomerController customer)
        {
            currentCustomer = customer;
            isReserved = false;
            tableState = TableState.Occupied;
        }

        [System.Serializable]
        public class DinerOrderInfo
        {
            public CustomerController customer;
            public RecipeSO recipe;
            public bool isServed;
            public bool isDeliveryReserved;
            public DishInstance deliveredDish;
            public string episodeOrderId; // ID de comanda de episodio narrativo (StoryEpisodeService)
        }

        public List<DinerOrderInfo> pendingDinerOrders = new List<DinerOrderInfo>();

        public void RegisterDinerOrder(CustomerController customer, RecipeSO order)
        {
            if (customer == null || order == null) return;
            var existing = pendingDinerOrders.Find(o => o.customer == customer);
            if (existing != null)
            {
                existing.recipe = order;
                existing.isServed = false;
                existing.isDeliveryReserved = false;
                existing.deliveredDish = null;
                existing.episodeOrderId = customer.CurrentEpisodeOrderId;
            }
            else
            {
                pendingDinerOrders.Add(new DinerOrderInfo
                {
                    customer = customer,
                    recipe = order,
                    isServed = false,
                    isDeliveryReserved = false,
                    deliveredDish = null,
                    episodeOrderId = customer.CurrentEpisodeOrderId
                });
            }

            currentOrder = order;
            if (tableCoordinatedDish == null) tableCoordinatedDish = order;
            tableState = TableState.WaitingFood;
        }

        public DinerOrderInfo FindPendingOrderForRecipe(RecipeSO recipe)
        {
            if (recipe == null) return null;
            return pendingDinerOrders.Find(o => !o.isServed && o.customer != null && o.recipe != null && o.recipe.recipeID == recipe.recipeID);
        }

        public DinerOrderInfo FindUnreservedOrderForRecipe(RecipeSO recipe)
        {
            if (recipe == null) return null;
            return pendingDinerOrders.Find(o => !o.isServed && !o.isDeliveryReserved && o.customer != null && o.customer.currentState == CustomerState.WaitingForFood && o.recipe != null && o.recipe.recipeID == recipe.recipeID);
        }

        public bool FulfillDinerOrder(DinerOrderInfo order, DishInstance dish)
        {
            if (order == null || dish == null || dish.recipeData == null || order.recipe == null
                || order.isServed || !pendingDinerOrders.Contains(order)
                || dish.recipeData.recipeID != order.recipe.recipeID)
            {
                return false;
            }
            order.isServed = true;
            order.isDeliveryReserved = false;
            order.deliveredDish = dish;

            bool allServed = true;
            foreach (var o in pendingDinerOrders)
            {
                if (!o.isServed)
                {
                    allServed = false;
                    break;
                }
            }

            if (allServed)
            {
                tableState = TableState.Eating;
            }
            else
            {
                tableState = TableState.WaitingFood;
            }
            return true;
        }

        public void RemoveDinerOrder(CustomerController customer)
        {
            if (customer == null) return;
            pendingDinerOrders.RemoveAll(o => o.customer == customer);
            if (pendingDinerOrders.Count == 0 && tableState == TableState.WaitingFood)
            {
                currentOrder = null;
            }
        }

        public void SetWaitingOrder(RecipeSO order)
        {
            currentOrder = order;
            tableState = TableState.WaitingFood;
            if (currentCustomer != null)
            {
                RegisterDinerOrder(currentCustomer, order);
            }
        }

        public bool HasUnservedOrders()
        {
            if (pendingDinerOrders == null || pendingDinerOrders.Count == 0) return currentOrder != null;
            foreach (var o in pendingDinerOrders)
            {
                if (!o.isServed) return true;
            }
            return false;
        }

        public void PlaceDish(DishInstance dish, Customers.CustomerController targetCustomer = null)
        {
            DinerOrderInfo matchingOrder = null;
            if (dish != null && pendingDinerOrders != null && pendingDinerOrders.Count > 0)
            {
                if (targetCustomer != null)
                {
                    matchingOrder = pendingDinerOrders.Find(o => o.customer == targetCustomer && OrderMatchesDish(o, dish));
                }
                else if (dish.targetCustomer is Customers.CustomerController directCustomer)
                {
                    matchingOrder = pendingDinerOrders.Find(o => o.customer == directCustomer && OrderMatchesDish(o, dish));
                }
                else if (dish.targetDinerOrder is DinerOrderInfo orderInfo)
                {
                    if (pendingDinerOrders.Contains(orderInfo) && OrderMatchesDish(orderInfo, dish)) matchingOrder = orderInfo;
                }
                else
                {
                    matchingOrder = pendingDinerOrders.Find(o => OrderMatchesDish(o, dish));
                }
                if (matchingOrder == null)
                {
                    Debug.LogWarning("[Table] El plato no coincide con ningun pedido pendiente; la mesa lo rechazo.");
                    return;
                }
            }

            servedDish = dish;

            if (dish != null)
            {
                if (!placedDishes.Contains(dish))
                {
                    placedDishes.Add(dish);
                }

                CustomerController customerForPlacement = targetCustomer != null ? targetCustomer : matchingOrder?.customer;
                TableSurfaceSlot slot = FindSlotForCustomer(customerForPlacement);
                if (slot != null)
                {
                    PlaceDishOnSlotInternal(dish, slot);
                }
                else
                {
                    dish.transform.SetParent(transform, false);
                    Vector3 targetLocalPos = dishSpot != null ? dishSpot.localPosition : new Vector3(0f, 0.2f, 0f);
                    dish.transform.localPosition = targetLocalPos;
                    dish.RefreshPresentationScale();
                    dish.motionAnimator?.RecalibrateOrigin(dish.transform.localPosition);
                    dish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.OnTable);
                }

                if (customerForPlacement != null)
                {
                    customerForPlacement.personalDish = dish;
                }

                if (matchingOrder != null)
                {
                    FulfillDinerOrder(matchingOrder, dish);
                }

                Save.SaveManager.ExistingInstance?.MarkDirty();
            }

            if (pendingDinerOrders != null && pendingDinerOrders.Count > 0)
            {
                bool allServed = true;
                foreach (var o in pendingDinerOrders)
                {
                    if (!o.isServed)
                    {
                        allServed = false;
                        break;
                    }
                }
                tableState = allServed ? TableState.Eating : TableState.WaitingFood;
            }
            else
            {
                tableState = TableState.Eating;
            }
        }

        private void PlaceDishOnSlotInternal(DishInstance dish, TableSurfaceSlot slot)
        {
            if (dish == null || slot == null) return;

            float heightH = GetTableSurfaceHeightOffset(
                out float pieceScale, out float scaleX, out float scaleY,
                out Vector3 visualCenter, out int baseOrder, out int hostSortLayerID);

            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
            Transform anchor = null;
            float dishOffsetY = 0.0140625f * pieceScale * scaleY;
            int dishOrder = baseOrder + 4;

            if (socketHost != null)
            {
                socketHost.EnsureSockets(allowPresentationRefresh: false);
                anchor = socketHost.PlaceInSlot(
                    slot.slotId,
                    dish.gameObject,
                    new Vector3(0f, dishOffsetY, 0f),
                    sortingOrderOverride: dishOrder);
            }

            slot.placedDish = dish;
            slot.servingState = TableSlotServingState.Served;
            slot.servedRecipeID = dish.recipeData != null ? dish.recipeData.recipeID : "";
            slot.servedDressingID = dish.appliedDressing != null ? dish.appliedDressing.ingredientID : "";
            slot.servedHeatLevel = dish.heatLevel;

            if (anchor == null)
            {
                dish.transform.SetParent(transform, false);
                dish.transform.localPosition = slot.localOffset + new Vector3(0f, dishOffsetY, 0f);
                SpriteRenderer dishSR = dish.dishRenderer != null ? dish.dishRenderer : dish.GetComponent<SpriteRenderer>();
                if (dishSR != null)
                {
                    dishSR.sortingLayerID = hostSortLayerID;
                    dishSR.sortingOrder = dishOrder;
                    dishSR.enabled = dishSR.sprite != null;
                }
                var childRenderers = dish.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var cr in childRenderers)
                {
                    if (cr != null && cr != dishSR)
                    {
                        cr.sortingLayerID = hostSortLayerID;
                        cr.sortingOrder = dishOrder + 1;
                    }
                }
            }
            else
            {
                SpriteRenderer dishSR = dish.dishRenderer != null ? dish.dishRenderer : dish.GetComponent<SpriteRenderer>();
                if (dishSR != null)
                {
                    dishSR.enabled = dishSR.sprite != null;
                }
            }

            // Emplatado V1: ajustar caja visible <= 0.21 x 0.18125 (50% en 1x1), sin rebote 1.35
            dish.SetCustomSurfaceFit(new Vector2(0.21f * pieceScale * scaleX, 0.18125f * pieceScale * scaleY));
            dish.motionAnimator?.RecalibrateOrigin(dish.transform.localPosition);
            dish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.OnTable);

            EnsurePlaceSettingVisual(slot, anchor, baseOrder, hostSortLayerID, pieceScale, scaleX, scaleY, isEmptyDirty: false);
            UpdatePaneraVisual(heightH, visualCenter, baseOrder, hostSortLayerID, scaleX, scaleY);
        }

        private static Sprite LoadServingSprite(ref Sprite cache, string name)
        {
            if (cache == null)
            {
                cache = Resources.Load<Sprite>(ServingResourcePrefix + name);
            }
            return cache;
        }

        private Transform GetOrCreateServingVisualsRoot()
        {
            Transform root = transform.Find(ServingVisualsRootName);
            if (root == null)
            {
                GameObject go = new GameObject(ServingVisualsRootName);
                root = go.transform;
                root.SetParent(transform, false);
                root.localPosition = Vector3.zero;
                root.localRotation = Quaternion.identity;
                root.localScale = Vector3.one;
            }
            return root;
        }

        private static void ConfigureServingPiece(
            Transform parent,
            string pieceName,
            Sprite sprite,
            Vector3 localPos,
            Vector2 desiredWorldSize,
            int sortingLayerID,
            int sortingOrder,
            Color tint)
        {
            Transform child = parent.Find(pieceName);
            GameObject go;
            if (child == null)
            {
                go = new GameObject(pieceName);
                child = go.transform;
                child.SetParent(parent, false);
            }
            else
            {
                go = child.gameObject;
            }

            go.SetActive(true);
            child.localPosition = localPos;
            child.localRotation = Quaternion.identity;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = sortingOrder;
            // R27: nunca renderizar cuadrados blancos si falta sprite
            sr.enabled = (sprite != null);

            if (sprite != null)
            {
                Vector2 spriteSize = sprite.bounds.size;
                Vector3 parentLossy = parent.lossyScale;
                float px = Mathf.Max(0.001f, Mathf.Abs(parentLossy.x));
                float py = Mathf.Max(0.001f, Mathf.Abs(parentLossy.y));
                float sx = spriteSize.x > 0.0001f ? (desiredWorldSize.x / spriteSize.x) / px : 1f;
                float sy = spriteSize.y > 0.0001f ? (desiredWorldSize.y / spriteSize.y) / py : 1f;
                child.localScale = new Vector3(sx, sy, 1f);
            }
            else
            {
                child.localScale = Vector3.one;
            }
        }

        private void EnsurePlaceSettingVisual(
            TableSurfaceSlot slot,
            Transform socketAnchor,
            int baseOrder,
            int hostSortLayerID,
            float pieceScale,
            float scaleX,
            float scaleY,
            bool isEmptyDirty)
        {
            if (slot == null) return;

            Transform visualsRoot = GetOrCreateServingVisualsRoot();
            string settingName = $"PlaceSetting_{slot.slotId}";

            if (slot.placeSettingVisual == null)
            {
                Transform existing = visualsRoot.Find(settingName);
                if (existing != null)
                {
                    slot.placeSettingVisual = existing.gameObject;
                }
                else
                {
                    // Migrar/reemplazar legado Placemat_<id> si existía serializado
                    Transform legacy = transform.Find($"Placemat_{slot.slotId}");
                    if (legacy != null)
                    {
                        if (Application.isPlaying) Destroy(legacy.gameObject);
                        else DestroyImmediate(legacy.gameObject);
                    }

                    GameObject settingGO = new GameObject(settingName);
                    settingGO.transform.SetParent(visualsRoot, false);
                    slot.placeSettingVisual = settingGO;
                }
            }
            else if (slot.placeSettingVisual.transform.parent != visualsRoot)
            {
                slot.placeSettingVisual.transform.SetParent(visualsRoot, false);
            }

            Transform settingT = slot.placeSettingVisual.transform;
            if (socketAnchor != null)
            {
                settingT.position = socketAnchor.position;
            }
            else
            {
                settingT.localPosition = slot.localOffset;
            }
            settingT.localRotation = Quaternion.identity;
            settingT.localScale = Vector3.one;
            slot.placeSettingVisual.SetActive(true);

            // En Emplatado_V1.md: d = -1 para West (O) y +1 para las demás sillas.
            float d = string.Equals(slot.slotId, "West", System.StringComparison.OrdinalIgnoreCase) ? -1f : 1f;
            float sx = pieceScale * scaleX;
            float sy = pieceScale * scaleY;

            Sprite individualSprite = UsesElquiIndividual()
                ? LoadServingSprite(ref cachedIndividualElqui, "individual_elqui")
                : LoadServingSprite(ref cachedIndividualGreda, "individual_greda");
            if (individualSprite == null)
            {
                if (cachedPlacematSprite == null)
                    cachedPlacematSprite = Resources.Load<Sprite>("Decorations/prop_placemat_linen");
                individualSprite = cachedPlacematSprite;
            }

            Sprite cubiertosSprite = LoadServingSprite(ref cachedCubiertos, "cubiertos");
            Sprite platoLozaSprite = LoadServingSprite(ref cachedPlatoLoza, "plato_loza");
            Sprite vasoAguaSprite = LoadServingSprite(ref cachedVasoAgua, "vaso_agua");

            // TODO(Codex): Proveer sprite dedicado 'plato_sucio.png' para el estado EmptyDirty (actualmente reutiliza plato_loza).
            Color plateTint = isEmptyDirty ? new Color(0.92f, 0.88f, 0.82f, 1f) : Color.white;

            // Capas exactas Emplatado_V1.md: individual (B+1) < cubiertos (B+2) < plato_loza (B+3) < comida (B+4) < vaso_agua (B+6)
            ConfigureServingPiece(
                settingT, "Individual", individualSprite,
                Vector3.zero,
                new Vector2(0.3125f * sx, 0.21875f * sy),
                hostSortLayerID, baseOrder + 1, Color.white);

            ConfigureServingPiece(
                settingT, "Cubiertos", cubiertosSprite,
                new Vector3(-d * 0.196875f * sx, 0f, 0f),
                new Vector2(0.0625f * sx, 0.16875f * sy),
                hostSortLayerID, baseOrder + 2, Color.white);

            ConfigureServingPiece(
                settingT, "PlatoLoza", platoLozaSprite,
                Vector3.zero,
                new Vector2(0.25f * sx, 0.25f * sy),
                hostSortLayerID, baseOrder + 3, plateTint);

            ConfigureServingPiece(
                settingT, "VasoAgua", vasoAguaSprite,
                new Vector3(d * 0.20625f * sx, 0.015625f * sy, 0f),
                new Vector2(0.125f * sx, 0.15625f * sy),
                hostSortLayerID, baseOrder + 6, Color.white);
        }

        private void UpdatePaneraVisual(
            float heightH,
            Vector3 visualCenter,
            int baseOrder,
            int hostSortLayerID,
            float scaleX,
            float scaleY)
        {
            // Emplatado_V1.md: panera central en mesas de 4+ (2x2 o mayores) cuando hay servicio lateral W/E y ninguna plaza N/S activa.
            bool allowPanera = Capacity >= 4 && CurrentSizeX >= 2;
            bool hasLateralActive = false;
            bool hasNorthSouthActive = false;

            if (allowPanera && surfaceSlots != null)
            {
                for (int i = 0; i < surfaceSlots.Count; i++)
                {
                    var s = surfaceSlots[i];
                    if (s == null || !s.IsOccupied) continue;
                    if (string.Equals(s.slotId, "West", System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(s.slotId, "East", System.StringComparison.OrdinalIgnoreCase))
                    {
                        hasLateralActive = true;
                    }
                    else if (s.slotId.StartsWith("N", System.StringComparison.OrdinalIgnoreCase) ||
                             s.slotId.StartsWith("S", System.StringComparison.OrdinalIgnoreCase))
                    {
                        hasNorthSouthActive = true;
                    }
                }
            }

            bool shouldShow = allowPanera && hasLateralActive && !hasNorthSouthActive;
            Transform visualsRoot = GetOrCreateServingVisualsRoot();
            Transform existingPanera = visualsRoot.Find(PaneraChildName);

            if (!shouldShow)
            {
                if (existingPanera != null) existingPanera.gameObject.SetActive(false);
                if (paneraVisual != null) paneraVisual.SetActive(false);
                return;
            }

            Sprite paneraSprite = LoadServingSprite(ref cachedPaneraAmasado, "panera_amasado");
            Vector3 paneraWorld = new Vector3(visualCenter.x, visualCenter.y + heightH, transform.position.z);
            Vector3 paneraLocal = visualsRoot.InverseTransformPoint(paneraWorld);
            paneraLocal.z = 0f;

            ConfigureServingPiece(
                visualsRoot, PaneraChildName, paneraSprite,
                paneraLocal,
                new Vector2(0.34375f * scaleX, 0.34375f * scaleY),
                hostSortLayerID, baseOrder + 3, Color.white);

            Transform created = visualsRoot.Find(PaneraChildName);
            paneraVisual = created != null ? created.gameObject : null;
        }

        /// <summary>
        /// Flujo tipo Sims: cuando un comensal termina de comer, la comida desaparece pero
        /// el plato vacío/sucio (plato_loza + servicio de mesa) permanece visible hasta que se limpie.
        /// </summary>
        public void MarkSlotEaten(CustomerController customer)
        {
            if (surfaceSlots == null) return;

            TableSurfaceSlot targetSlot = null;
            if (customer != null)
            {
                if (customer.personalDish != null)
                {
                    targetSlot = surfaceSlots.Find(s => s.placedDish == customer.personalDish);
                }
                if (targetSlot == null && customer.assignedChair != null)
                {
                    targetSlot = surfaceSlots.Find(s => s.boundChair == customer.assignedChair && s.servingState == TableSlotServingState.Served);
                }
            }

            if (targetSlot != null)
            {
                TransitionSlotToEmptyDirty(targetSlot);
                Save.SaveManager.ExistingInstance?.MarkDirty();
            }
        }

        private void TransitionSlotToEmptyDirty(TableSurfaceSlot slot)
        {
            if (slot == null) return;

            if (slot.placedDish != null)
            {
                DishInstance d = slot.placedDish;
                placedDishes.Remove(d);
                if (servedDish == d) servedDish = null;

                FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
                socketHost?.ReleaseItem(d.gameObject);

                if (Application.isPlaying) Destroy(d.gameObject);
                else DestroyImmediate(d.gameObject);
                slot.placedDish = null;
            }

            slot.servingState = TableSlotServingState.EmptyDirty;

            float heightH = GetTableSurfaceHeightOffset(
                out float pieceScale, out float scaleX, out float scaleY,
                out Vector3 visualCenter, out int baseOrder, out int hostSortLayerID);
            FurnitureSocketHost host = GetComponent<FurnitureSocketHost>();
            Transform anchor = host != null ? host.GetSocket(slot.slotId) : null;

            EnsurePlaceSettingVisual(slot, anchor, baseOrder, hostSortLayerID, pieceScale, scaleX, scaleY, isEmptyDirty: true);
            UpdatePaneraVisual(heightH, visualCenter, baseOrder, hostSortLayerID, scaleX, scaleY);
        }

        public bool HasAnyActiveServingVisuals()
        {
            if (surfaceSlots == null) return false;
            for (int i = 0; i < surfaceSlots.Count; i++)
            {
                var s = surfaceSlots[i];
                if (s != null && s.servingState != TableSlotServingState.Empty)
                    return true;
            }
            return false;
        }

        public DishInstance GetDishForCustomer(CustomerController customer)
        {
            if (customer == null) return servedDish;
            if (customer.personalDish != null) return customer.personalDish;

            if (surfaceSlots != null)
            {
                foreach (var slot in surfaceSlots)
                {
                    if (slot.boundChair != null && slot.boundChair == customer.assignedChair && slot.placedDish != null)
                    {
                        return slot.placedDish;
                    }
                }
            }

            if (pendingDinerOrders != null)
            {
                var order = pendingDinerOrders.Find(o => o.customer == customer);
                if (order != null && order.deliveredDish != null)
                {
                    return order.deliveredDish;
                }
            }

            return servedDish;
        }

        private static bool OrderMatchesDish(DinerOrderInfo order, DishInstance dish)
        {
            return order != null && !order.isServed && order.customer != null && order.recipe != null
                && dish != null && dish.recipeData != null && order.recipe.recipeID == dish.recipeData.recipeID;
        }

        public void MarkDirty()
        {
            tableState = TableState.Dirty;
            needsCleaning = true;
            isCleaningReserved = false;
            currentCustomer = null;

            // Convertir cualquier plato aún servido en plato vacío/sucio persistente sobre la mesa
            if (surfaceSlots != null)
            {
                for (int i = 0; i < surfaceSlots.Count; i++)
                {
                    var slot = surfaceSlots[i];
                    if (slot != null && (slot.servingState == TableSlotServingState.Served || slot.placedDish != null))
                    {
                        TransitionSlotToEmptyDirty(slot);
                    }
                }
            }

            // Si ya tenemos vajilla Sims persistente en la mesa, no apilar el indicador genérico encima
            if (HasAnyActiveServingVisuals())
            {
                if (dirtyIndicator != null)
                {
                    dirtyIndicator.SetActive(false);
                }
            }
            else if (dirtyIndicator != null)
            {
                dirtyIndicator.SetActive(true);
            }
            else
            {
                // Fallback para mesas sucias sin servicio individual previo
                CreateDefaultDirtyVisual();
            }

            foreach (var chair in chairs)
            {
                if (chair != null) chair.SetOccupied(false);
            }

            Save.SaveManager.ExistingInstance?.MarkDirty();
        }

        public void StartCleaning()
        {
            tableState = TableState.Cleaning;
            isCleaningReserved = true;
        }

        public void FinishCleaning()
        {
            ClearAllPlacedDishes();

            if (dirtyIndicator != null)
            {
                dirtyIndicator.SetActive(false);
            }

            currentOrder = null;
            currentCustomer = null;
            tableCoordinatedDish = null;
            pendingDinerOrders.Clear();
            isReserved = false;
            isCleaningReserved = false;
            needsCleaning = false;
            tableState = TableState.Available;
            Save.SaveManager.ExistingInstance?.MarkDirty();
        }

        public void ClearAllPlacedDishes()
        {
            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();

            if (placedDishes != null)
            {
                foreach (var d in placedDishes)
                {
                    if (d != null)
                    {
                        socketHost?.ReleaseItem(d.gameObject);
                        if (Application.isPlaying) Destroy(d.gameObject);
                        else DestroyImmediate(d.gameObject);
                    }
                }
                placedDishes.Clear();
            }

            if (servedDish != null)
            {
                socketHost?.ReleaseItem(servedDish.gameObject);
                if (Application.isPlaying) Destroy(servedDish.gameObject);
                else DestroyImmediate(servedDish.gameObject);
            }
            servedDish = null;

            if (surfaceSlots != null)
            {
                foreach (var slot in surfaceSlots)
                {
                    if (slot == null) continue;
                    socketHost?.Release(slot.slotId);
                    slot.placedDish = null;
                    slot.servingState = TableSlotServingState.Empty;
                    slot.servedRecipeID = "";
                    slot.servedDressingID = "";
                    slot.servedHeatLevel = 1f;
                    if (slot.placeSettingVisual != null)
                    {
                        slot.placeSettingVisual.SetActive(false);
                    }
                }
            }

            if (paneraVisual != null)
            {
                paneraVisual.SetActive(false);
            }
            Transform visualsRoot = transform.Find(ServingVisualsRootName);
            if (visualsRoot != null)
            {
                Transform paneraT = visualsRoot.Find(PaneraChildName);
                if (paneraT != null) paneraT.gameObject.SetActive(false);
            }
        }

        public void ClearTable()
        {
            // If the table is dirty or being cleaned, do NOT reset it to Available!
            if (tableState == TableState.Dirty || tableState == TableState.Cleaning || needsCleaning)
            {
                currentCustomer = null;
                return;
            }
            FinishCleaning();
        }

        // =========================================================================
        // PERSISTENCIA SIMS DE PLATOS Y VAJILLA EN MESA (SaveManager / R19)
        // =========================================================================

        public Save.TableServingSaveEntry PopulateServingSaveEntry()
        {
            var entry = new Save.TableServingSaveEntry
            {
                tableInstanceID = instanceID ?? "",
                gridX = gridPosition.x,
                gridY = gridPosition.y,
                isDirty = (needsCleaning || tableState == TableState.Dirty || tableState == TableState.Cleaning),
                slots = new List<Save.TableSlotSaveEntry>()
            };

            if (surfaceSlots != null)
            {
                for (int i = 0; i < surfaceSlots.Count; i++)
                {
                    var slot = surfaceSlots[i];
                    if (slot == null || slot.servingState == TableSlotServingState.Empty) continue;

                    string recipeId = slot.servedRecipeID;
                    string dressingId = slot.servedDressingID;
                    float heat = slot.servedHeatLevel;
                    if (slot.placedDish != null)
                    {
                        if (slot.placedDish.recipeData != null) recipeId = slot.placedDish.recipeData.recipeID;
                        if (slot.placedDish.appliedDressing != null) dressingId = slot.placedDish.appliedDressing.ingredientID;
                        heat = slot.placedDish.heatLevel;
                    }

                    entry.slots.Add(new Save.TableSlotSaveEntry
                    {
                        slotId = slot.slotId ?? "",
                        recipeID = recipeId ?? "",
                        servingState = (int)slot.servingState,
                        appliedDressingID = dressingId ?? "",
                        heatLevel = heat
                    });
                }
            }

            return entry;
        }

        public void RestoreServingFromEntry(Save.TableServingSaveEntry entry)
        {
            if (entry == null) return;
            EnsureSurfaceSlots();
            ClearAllPlacedDishes();

            bool anyRestoredDirty = false;
            bool anyRestoredServed = false;

            if (entry.slots != null)
            {
                for (int i = 0; i < entry.slots.Count; i++)
                {
                    var slotEntry = entry.slots[i];
                    if (slotEntry == null || string.IsNullOrEmpty(slotEntry.slotId)) continue;

                    TableSlotServingState state = (TableSlotServingState)slotEntry.servingState;
                    if (state == TableSlotServingState.Empty) continue;

                    TableSurfaceSlot slot = surfaceSlots.Find(s =>
                        s != null && string.Equals(s.slotId, slotEntry.slotId, System.StringComparison.OrdinalIgnoreCase));
                    if (slot == null) continue;

                    slot.servedRecipeID = slotEntry.recipeID ?? "";
                    slot.servedDressingID = slotEntry.appliedDressingID ?? "";
                    slot.servedHeatLevel = slotEntry.heatLevel;

                    if (state == TableSlotServingState.Served && !string.IsNullOrEmpty(slotEntry.recipeID))
                    {
                        RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{slotEntry.recipeID}");
                        if (recipe != null)
                        {
                            GameObject dishGO = new GameObject($"Dish_{recipe.recipeName}");
                            DishInstance restoredDish = dishGO.AddComponent<DishInstance>();
                            restoredDish.Setup(recipe);
                            if (!string.IsNullOrEmpty(slotEntry.appliedDressingID))
                            {
                                IngredientSO dressing = Resources.Load<IngredientSO>($"Ingredients/{slotEntry.appliedDressingID}");
                                if (dressing != null) restoredDish.ApplyDressing(dressing);
                            }
                            restoredDish.heatLevel = slotEntry.heatLevel;
                            if (!placedDishes.Contains(restoredDish)) placedDishes.Add(restoredDish);
                            servedDish = restoredDish;
                            PlaceDishOnSlotInternal(restoredDish, slot);
                            anyRestoredServed = true;
                            continue;
                        }
                    }

                    // Estado EmptyDirty (o fallback si la receta no pudo cargarse)
                    TransitionSlotToEmptyDirty(slot);
                    anyRestoredDirty = true;
                }
            }

            if (entry.isDirty || anyRestoredDirty)
            {
                needsCleaning = true;
                tableState = TableState.Dirty;
                isCleaningReserved = false;
                if (HasAnyActiveServingVisuals())
                {
                    if (dirtyIndicator != null) dirtyIndicator.SetActive(false);
                }
                else
                {
                    CreateDefaultDirtyVisual();
                }
            }
            else if (anyRestoredServed)
            {
                needsCleaning = false;
                tableState = TableState.Eating;
            }

            hasRestoredServingFromSave = true;
        }

        public static void PopulateAllTablesSaveData(Save.SaveData data)
        {
            if (data == null) return;
            if (Save.SaveManager.IsNonRestaurantGameplayScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                return;
            }
            if (data.tableServings == null)
            {
                data.tableServings = new List<Save.TableServingSaveEntry>();
            }
            data.tableServings.Clear();

#if UNITY_6000_0_OR_NEWER
            Table[] tables = FindObjectsByType<Table>();
#elif UNITY_2023_1_OR_NEWER
            Table[] tables = FindObjectsByType<Table>(FindObjectsSortMode.None);
#else
            Table[] tables = FindObjectsOfType<Table>();
#endif
            if (tables == null) return;

            for (int i = 0; i < tables.Length; i++)
            {
                Table table = tables[i];
                if (table == null || table.IsBeingDestroyed || !table.gameObject.activeInHierarchy) continue;

                var entry = table.PopulateServingSaveEntry();
                if (entry.isDirty || (entry.slots != null && entry.slots.Count > 0))
                {
                    data.tableServings.Add(entry);
                }
            }
        }

        public static void RestoreAllTablesFromSave(Save.SaveData data)
        {
            if (data == null || data.tableServings == null || data.tableServings.Count == 0) return;

#if UNITY_6000_0_OR_NEWER
            Table[] tables = FindObjectsByType<Table>();
#elif UNITY_2023_1_OR_NEWER
            Table[] tables = FindObjectsByType<Table>(FindObjectsSortMode.None);
#else
            Table[] tables = FindObjectsOfType<Table>();
#endif
            if (tables == null) return;

            for (int i = 0; i < tables.Length; i++)
            {
                Table table = tables[i];
                if (table == null || table.IsBeingDestroyed || !table.gameObject.activeInHierarchy) continue;
                var match = FindMatchingServingEntry(data.tableServings, table);
                if (match != null)
                {
                    table.RestoreServingFromEntry(match);
                }
            }
        }

        private void TryRestoreServingFromSaveManager()
        {
            if (hasRestoredServingFromSave) return;
            var save = Save.SaveManager.ExistingInstance?.CurrentSave;
            if (save == null || save.tableServings == null || save.tableServings.Count == 0) return;

            var match = FindMatchingServingEntry(save.tableServings, this);
            if (match != null)
            {
                RestoreServingFromEntry(match);
            }
        }

        private static Save.TableServingSaveEntry FindMatchingServingEntry(List<Save.TableServingSaveEntry> entries, Table table)
        {
            if (entries == null || table == null) return null;

            if (!string.IsNullOrEmpty(table.instanceID))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e != null && !string.IsNullOrEmpty(e.tableInstanceID) &&
                        string.Equals(e.tableInstanceID, table.instanceID, System.StringComparison.Ordinal))
                    {
                        return e;
                    }
                }
            }

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && e.gridX == table.gridPosition.x && e.gridY == table.gridPosition.y)
                {
                    return e;
                }
            }

            return null;
        }

        private void CreateDefaultDirtyVisual()
        {
            if (dirtyIndicator == null)
            {
                dirtyIndicator = new GameObject("DirtyVisual");
                dirtyIndicator.transform.SetParent(transform);
                dirtyIndicator.transform.localPosition = new Vector3(0f, 0.22f, 0f);

                SpriteRenderer sr = dirtyIndicator.AddComponent<SpriteRenderer>();
                SpriteRenderer baseSR = GetComponent<SpriteRenderer>();
                sr.sortingOrder = (baseSR != null ? baseSR.sortingOrder : 10) + 7;

                if (cachedDirtySprite == null)
                {
                    cachedDirtySprite = Resources.Load<Sprite>("Decorations/prop_table_dirty_dishes");
                }

                if (cachedDirtySprite != null)
                {
                    sr.sprite = cachedDirtySprite;
                }
                else
                {
                    sr.enabled = false;
                }
            }
            dirtyIndicator.SetActive(true);
        }

        protected override void OnDestroy()
        {
            IsBeingDestroyed = true;
            ClearAllPlacedDishes();
            UnlinkAllChairs(reparent: false);
            base.OnDestroy();
        }
    }
}

