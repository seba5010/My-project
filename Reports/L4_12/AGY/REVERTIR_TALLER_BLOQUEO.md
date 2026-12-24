# REVERTIR_TALLER_BLOQUEO — Reversión de BUG-01/02/03, Conservación de BUG-04 y Corrección de Pruebas EditMode

**Fecha**: 2026-12-24  
**Restricciones respetadas**: Sin ejecutar Unity, sin `git commit/push/reset/checkout/clean/stash/add`, sin borrar archivos, sin instalar paquetes, sin tocar arte, escenas, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, recompensas ni fórmulas de economía, y sin `while` sin límite.

---

## 1. Reversión Completa de BUG-01, BUG-02 y BUG-03

- **BUG-01 (`Assets/_Projet/Scripts/Building/BuildManager.cs`)**:
  - Se eliminaron `IsCraftingStationFurnitureId` y la sobrecarga de 3 parámetros `CanPurchaseFurniture(string id, bool cropsUnlocked, bool craftingUnlocked)`.
  - Se restauró `CanPurchaseFurniture(string id, bool cropsUnlocked)` y `CanPurchaseFurniture(string id)` al comportamiento original (únicamente `station_horno` y `station_horno_stone` requieren `exp_crops`). Las estaciones y electrodomésticos de cocina (`station_juguera`, `station_cafetera`, `station_molino`, `station_microondas`, etc.) vuelven a ser comprables sin requerir `exp_crafting`.
- **BUG-02 (`Assets/_Projet/Scripts/Crafting/CraftingStation.cs`, `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`)**:
  - En `CraftingStation.cs` se restauró `CanInteract => true;`, se eliminó `IsCraftingUsageAllowed()` y se quitó la guarda en `StartCraftingImmediate`.
  - En `ApplianceWorkstation.cs` se eliminaron las guardas `IsCraftingUsageAllowed()` en `Interact()` y `CheckForActor(...)`.
- **BUG-03 (`Assets/_Projet/Scripts/Building/BuildManager.cs`)**:
  - Se eliminaron `KitchenAndCraftingZones` y `IsFurnitureZoneAllowed`, restaurando `GridManager.Instance.IsAreaInAllowedZones(...)` en `UpdateGhostPosition`, `CountertopTarget` y `EnsureCountertopSupport`.

---

## 2. Conservación de BUG-04 y Corrección de Ruta A* Pre-Compra (`GridManager.cs`, `GridPathfinding.cs`)

- **BUG-04 conservado**: Se mantienen intactos `GridManager.UnblockDoorwayCell(int x, int y)` y `RestaurantExpansionRoom.UnblockDoorwayGridCells()` para abrir los vanos de `exp_terrace` y `exp_crafting` tras desbloquearse.
- **Causa raíz de la falla `Terraza_BlocksBeforePurchase` (línea 310)**:
  - `GridManager.LockZoneArea` marcaba `cells[x, y].isUnlocked = false`, pero dejaba `isWalkable = true` y `GridManager.IsWalkable(x, y)` no validaba `isUnlocked`. Por ello, A* salía por la puerta principal `(14, 16..17)` hacia `Exterior` `(14, 18..20)` y entraba a la celda bloqueada `(10, 20)` de la terraza. Además, sin validar `targetCell.isUnlocked` al inicio de `GridPathfinding.FindPath`, `GetContiguousUnwalkablePerimeter` rodearía por el exterior hasta el borde de la zona bloqueada.
- **Corrección**:
  - En `GridManager.IsWalkable(int x, int y)`: ahora exige `cells[x, y].isWalkable && cells[x, y].isUnlocked`.
  - En `GridPathfinding.FindPath`: retorna `null` inmediatamente si `targetCell != null && !targetCell.isUnlocked`.

---

## 3. Corrección de Pruebas EditMode

- **`Assets/_Projet/Scripts/Core/Editor/TallerTerrazaEditModeTests.cs`**:
  - Se reemplazó `Taller_CraftingStations_RequireExpCrafting_ToPurchaseUseAndPlaceInTaller` por `Taller_BaseAppliancesRemainAvailable_AndExpCraftingUnlocksRoomAndAStarRoute`, verificando que los electrodomésticos/estaciones base (`station_molino`, `station_juguera`, `station_cafetera`, `station_microondas`, `station_prensalactea`) se compran y usan sin `exp_crafting`, mientras que la sala `ZoneType.Crafting` y su ruta A* permanecen bloqueadas antes de comprar `exp_crafting` y se abren después de comprarla.
- **`Assets/_Projet/Scripts/Core/Editor/HuertoInteriorEditModeTests.cs`**:
  - En `CompraHuerto_HabilitaSeisParcelas_YNoDuplicaAlRecargar` (línea 217) y `HornoALena_DisponibleEnCatalogoSoloConExpCropsComprada` (línea 437): se gestionó la doble confirmación de efectivo (`CashConfirmation`) al invocar `expManager.UnlockExpansion(expCrops)`.
  - En `HornoALena_DisponibleEnCatalogoSoloConExpCropsComprada` (línea 421): se creó `HuertoTest_BuildUI` con `typeof(RectTransform)` para evitar que `UIScrollHelper.EnsureScrollRectSetup` reemplace y destruya el `Transform` padre de `itemsContainerGO` al añadir `RectMask2D`/`ScrollRect`.
- **`Assets/_Projet/Scripts/Core/Editor/MenuPartidasEditModeTests.cs`**:
  - En `C_NewGame_Confirmed_ResetsSaveDataStaticManagersAndNoticeQueues` (línea 306): `OrderBoardService.GetActiveOrders()` filtra entradas sin ticket `Table.DinerOrderInfo` (`FindTicket(order) == null`), por lo que la prueba ahora verifica directamente `activeOrdersDict.Count == 1` antes del reinicio y `board.GetActiveOrders().Count == 0` / `activeOrdersDict.Count == 0` después.

---

## 4. Precompilación (`python Reports/Dispatch/precompila.py`)

Resultado (código de salida `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (161 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
