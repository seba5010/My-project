using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// Servicio de Fusión de Cocinas para Multijugador Cooperativo P2P (Villa del Chef).
    /// Cuando dos jugadores se conectan en cooperativo, fusiona dinámicamente los diseños
    /// de cocina de ambos jugadores en un único restaurante integrado:
    /// - El anfitrión conserva su cocina principal en el ala este (X: 8..23).
    /// - La cocina del invitado se mapea al ala cooperativa (ala oeste X: 0..7) o casillas complementarias.
    /// - Al desconectar, se restaura limpiamente el diseño individual original del anfitrión
    ///   sin modificar ni sobreescribir la partida real en disco.
    /// </summary>
    public class CoopKitchenFusionService : MonoBehaviour
    {
        public static CoopKitchenFusionService Instance { get; private set; }

        public bool IsFusionActive { get; private set; }
        public string GuestChefName { get; private set; } = "";
        public int MergedItemCount { get; private set; } = 0;

        public event Action<bool> OnKitchenFusionStateChanged;

        private List<PlacedFurnitureData> _hostSoloSnapshot = new List<PlacedFurnitureData>();
        private readonly List<GridObject> _spawnedGuestObjects = new List<GridObject>();
        private RectInt _originalKitchenBounds = new RectInt(8, 1, 16, 6);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Exporta la cocina actual del jugador local para enviarla al anfitrión en cooperativo.
        /// </summary>
        public static CoopKitchenLayoutPayload CreateLocalKitchenExportPayload()
        {
            var payload = new CoopKitchenLayoutPayload();
            payload.chefName = ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.playerName : null)) ?? "Chef";
            payload.kitchenTheme = "Tradicional";

            if (BuildManager.Instance != null && BuildManager.Instance.activeFurniture != null)
            {
                foreach (var obj in BuildManager.Instance.activeFurniture)
                {
                    if (obj == null || obj.furnitureData == null) continue;
                    if (IsKitchenItem(obj))
                    {
                        payload.furnitureItems.Add(new CoopFurnitureItem
                        {
                            furnitureID = obj.furnitureData.furnitureID,
                            gridX = obj.gridPosition.x,
                            gridY = obj.gridPosition.y,
                            rotationDegrees = obj.rotationDegrees
                        });
                    }
                }
            }

            return payload;
        }

        private static bool IsKitchenItem(GridObject obj)
        {
            if (obj == null || obj.furnitureData == null) return false;
            var f = obj.furnitureData;
            return f.category == FurnitureCategory.Cocina ||
                   f.furnitureID.StartsWith("station_") ||
                   f.furnitureID.StartsWith("kitchen_") ||
                   f.furnitureID.StartsWith("stove_") ||
                   f.furnitureID.StartsWith("grill_");
        }

        /// <summary>
        /// Fusiona la cocina del invitado en el restaurante cooperativo del anfitrión.
        /// </summary>
        public bool ApplyGuestKitchenLayout(CoopKitchenLayoutPayload payload)
        {
            if (payload == null || payload.furnitureItems == null) return false;

            if (IsFusionActive)
            {
                RestoreSoloKitchen();
            }

            // 1. Respaldar estado individual del anfitrión
            CaptureHostSoloSnapshot();

            // 2. Expandir el área de cocina para albergar la fusión cooperativa
            if (GridManager.Instance != null)
            {
                _originalKitchenBounds = GridManager.Instance.kitchenBounds;
                // Ala oeste cooperativa: X: 0..7, Y: 1..6
                GridManager.Instance.ExpandKitchenArea(new RectInt(0, 1, 8, 6));
            }

            // 3. Mapear e instanciar los muebles del invitado en el ala cooperativa
            GuestChefName = payload.chefName;
            _spawnedGuestObjects.Clear();

            int westX = 0;
            int westY = 1;

            foreach (var item in payload.furnitureItems)
            {
                if (item == null || string.IsNullOrEmpty(item.furnitureID)) continue;

                var furnSO = Resources.Load<FurnitureSO>($"Furniture/{item.furnitureID}");
                if (furnSO == null) continue;

                // Calcular posición cooperativa en el ala oeste (X: 0..7)
                int targetX = (item.gridX >= 8) ? (item.gridX - 8) : item.gridX;
                targetX = Mathf.Clamp(targetX, 0, 7);
                int targetY = Mathf.Clamp(item.gridY, 1, 5);

                // Evitar solapamientos si la casilla ya está ocupada
                Vector2Int pos = ResolveAvailableCoopSlot(targetX, targetY, furnSO.sizeX, furnSO.sizeY, ref westX, ref westY);

                if (BuildManager.Instance != null)
                {
                    var gridObj = BuildManager.Instance.CreateFunctionalFurniture(furnSO);
                    if (gridObj != null)
                    {
                        gridObj.instanceID = "coop_guest_" + Guid.NewGuid().ToString("N");
                        gridObj.Setup(furnSO, pos, item.rotationDegrees);
                        BuildManager.Instance.activeFurniture.Add(gridObj);
                        _spawnedGuestObjects.Add(gridObj);
                    }
                }
            }

            IsFusionActive = true;
            MergedItemCount = _spawnedGuestObjects.Count;
            OnKitchenFusionStateChanged?.Invoke(true);

            Debug.Log($"[CoopKitchenFusionService] ¡Cocinas fusionadas! El diseño de {payload.chefName} ({MergedItemCount} muebles) se integró exitosamente al restaurante.");
            return true;
        }

        private Vector2Int ResolveAvailableCoopSlot(int preferredX, int preferredY, int sizeX, int sizeY, ref int westX, ref int westY)
        {
            var grid = GridManager.Instance;
            if (grid == null) return new Vector2Int(preferredX, preferredY);

            if (grid.IsAreaAvailable(preferredX, preferredY, sizeX, sizeY))
            {
                return new Vector2Int(preferredX, preferredY);
            }

            // Búsqueda secuencial en el ala oeste (X: 0..7, Y: 1..5)
            for (int y = 1; y <= 5; y++)
            {
                for (int x = 0; x <= 7 - (sizeX - 1); x++)
                {
                    if (grid.IsAreaAvailable(x, y, sizeX, sizeY))
                    {
                        return new Vector2Int(x, y);
                    }
                }
            }

            return new Vector2Int(preferredX, preferredY);
        }

        /// <summary>
        /// Restaura la cocina individual del anfitrión al finalizar la sesión cooperativa.
        /// </summary>
        public void RestoreSoloKitchen()
        {
            if (!IsFusionActive) return;

            // 1. Destruir objetos del invitado
            foreach (var obj in _spawnedGuestObjects)
            {
                if (obj != null)
                {
                    obj.UnregisterFromGrid();
                    if (BuildManager.Instance != null)
                    {
                        BuildManager.Instance.activeFurniture.Remove(obj);
                    }
                    Destroy(obj.gameObject);
                }
            }
            _spawnedGuestObjects.Clear();

            // 2. Restaurar límites de cocina del anfitrión
            if (GridManager.Instance != null)
            {
                GridManager.Instance.SetRoomBounds(_originalKitchenBounds, GridManager.Instance.diningBounds, true);
                GridManager.Instance.RegisterWallObstacles();
            }

            IsFusionActive = false;
            GuestChefName = "";
            MergedItemCount = 0;
            OnKitchenFusionStateChanged?.Invoke(false);

            Debug.Log("[CoopKitchenFusionService] Restaurante restaurado al diseño individual del anfitrión.");
        }

        private void CaptureHostSoloSnapshot()
        {
            _hostSoloSnapshot.Clear();
            if (BuildManager.Instance != null && BuildManager.Instance.activeFurniture != null)
            {
                foreach (var obj in BuildManager.Instance.activeFurniture)
                {
                    if (obj == null || obj.furnitureData == null) continue;
                    _hostSoloSnapshot.Add(new PlacedFurnitureData
                    {
                        furnitureID = obj.furnitureData.furnitureID,
                        gridX = obj.gridPosition.x,
                        gridY = obj.gridPosition.y,
                        rotationDegrees = obj.rotationDegrees,
                        instanceID = obj.instanceID
                    });
                }
            }
        }
    }
}
