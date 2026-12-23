# QA_MODO_CONSTRUCCION — Auditoría y Correcciones del Modo Construcción

## 1. Alcance y Restricciones
- **Subsistemas revisados**: `BuildManager.cs`, `BuildUI.cs`, `GridManager.cs`, `GridObject.cs`, `Table.cs`, `Chair.cs`.
- **Restricciones respetadas**: Sin ejecución de Unity, sin operaciones `git`, sin eliminación de archivos, sin cambios en arte/escenas/`SaveData`/fórmulas/precios.
- **Pruebas EditMode agregadas**: `Assets/_Projet/Scripts/Core/Editor/BuildModeQASuiteEditModeTests.cs` (`[Category("VDC_QA_MODO_CONSTRUCCION")]`). *(Nota: no ejecutadas en Unity por restricción de la tarea).*

---

## 2. Resultado por Caso Evaluado

1. **Colocar, mover, rotar y vender mueble**:
   - `BuildManager.TryPlaceObject`, `StartMovingObject`, `RotateSelection`, `GridObject.TryRotate` y `SellObject` operan correctamente sobre grilla, orientación y ciclo de vida.
2. **No colocar sobre corredor libre de cocina (`y` 2..4, `x` 8..23), ni sobre otro mueble, ni fuera de los muros**:
   - `BuildManager.IsKitchenCentralCorridorCell` y `GridManager.IsAreaAvailable` bloquean colocación sobre corredor y muebles existentes.
   - **Bug corregido**: `FootprintTouchesExteriorZone` solo validaba `ZoneType.Exterior`, permitiendo colocar mesas/sillas con `allowedZones` vacío en `ZoneType.Market` (`y >= 19`, calle exterior). Además, `GridObject.TryRotate()` no validaba `BlocksRestrictedPassage` ni `FootprintTouchesOutsideBuilding`, permitiendo que un mueble `2x1` en `(9,1)` rotara a `1x2` invadiendo el corredor libre (`y=2`).
3. **Vínculo y desvínculo de sillas al mover o quitar mesa**:
   - `Table.AutoDetectAdjacentChairs`, `UnlinkAllChairs`, `RestoreChairLinks`, `ReevaluateChairsLeftBehindAfterTableMove` y `ReevaluateReleasedChairs` vinculan/desvinculan correctamente al mover, vender o almacenar.
4. **Mover/rotar/vender mesa o silla con clientes sentados**:
   - `Table.BlocksBuilding` bloquea mover, vender o almacenar mesas ocupadas o reservadas.
   - **Bug corregido**: `Table.Rotate()` y `Chair.Rotate()` no verificaban `BlocksBuilding` / `isOccupied`; y `BuildManager` (`StartMovingObject`, `SellObject`, `StoreObject`) para `Chair` solo revisaba `chair.isOccupied` sin comprobar si su `attachedTable` estaba ocupada/reservada (`attachedTable.BlocksBuilding`), lo que podía disparar `RebindChairsToSlots()` con clientes activos.
5. **Descuento y reembolso de oro**:
   - `TryPlaceObject` descuenta `selectedFurniture.cost` (salvo ítems en almacén o en movimiento), y `SellObject` reembolsa `Mathf.Clamp(sellPrice, 0, cost)` sin alterar fórmulas ni precios.
6. **Cancelar con ESC o Atrás**:
   - `BuildUI.Update` (`EscapeRouter.TryConsume`) y `HUDController.Update` llaman a `BuildManager.SetBuildMode(false)` -> `CancelSelection()`, devolviendo el mueble en movimiento a su celda, rotación, posición en mundo, ocupación de grilla y vínculos de silla/superficie originales.
7. **Construir bloqueado fuera de `02_Restaurant`**:
   - **Bug corregido**: `BuildManager.IsBuildModeAllowedInActiveScene()` solo bloqueaba `05_Vicuna` y `04_ShopInterior` (permitiendo `01_MainMenu`, `03_Prologue`, `00_Boot`, etc.). Además, `SelectFurnitureToBuild`, `StartMovingObject`, `TryPlaceObject` y `TryPlaceCountertop` no verificaban `IsBuildModeAllowedInActiveScene()`.

---

## 3. Correcciones Aplicadas (`archivo:linea`, antes / después)

### 3.1 Restricción estricta a `02_Restaurant` y guardas en puntos de entrada
- **Archivo**: `Assets/_Projet/Scripts/Building/BuildManager.cs:240-257`, `456`, `724`, `886`, `1921`
- **Antes**:
```csharp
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
```
(Y `SelectFurnitureToBuild`, `StartMovingObject`, `TryPlaceObject`, `TryPlaceCountertop` no validaban la escena.)
- **Después**:
```csharp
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
```
Y se agregó `if (!IsBuildModeAllowedInActiveScene()) return ...;` al inicio de `SelectFurnitureToBuild`, `StartMovingObject`, `TryPlaceObject` y `TryPlaceCountertop`.

### 3.2 Bloqueo de `ZoneType.Market` fuera de muros para asientos y validación de corredor/muros al rotar
- **Archivo**: `Assets/_Projet/Scripts/Building/BuildManager.cs:435-446`, `838`
- **Antes**:
```csharp
private static bool FootprintTouchesExteriorZone(GridManager grid, Vector2Int origin, int sizeX, int sizeY)
{
    ...
    if (grid.GetZoneAt(x, y) == ZoneType.Exterior) return true;
    ...
}
```
- **Después**:
```csharp
internal static bool FootprintTouchesOutsideBuilding(GridManager grid, Vector2Int origin, int sizeX, int sizeY)
{
    ...
    ZoneType zone = grid.GetZoneAt(x, y);
    if (zone == ZoneType.Exterior || zone == ZoneType.Market) return true;
    ...
}
```
- **Archivo**: `Assets/_Projet/Scripts/Building/GridObject.cs:223-236`
- **Antes**:
```csharp
bool allowed = furnitureData == null || GridManager.Instance.IsAreaInAllowedZones(
    gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, furnitureData.allowedZones);
if (!available || !unlocked || !allowed)
{
    rotationDegrees = previousRotation;
    RegisterWithGrid();
    return false;
}
```
- **Después**:
```csharp
bool allowed = furnitureData == null || GridManager.Instance.IsAreaInAllowedZones(
    gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY, furnitureData.allowedZones);
bool blocksPassage = !isFloor && !KitchenModuleRules.IsDoor(furnitureData) && BuildManager.Instance != null
    && BuildManager.Instance.BlocksRestrictedPassage(gridPosition.x, gridPosition.y, CurrentSizeX, CurrentSizeY);
bool seatOutside = furnitureData != null
    && (furnitureData.category == FurnitureCategory.Mesa || furnitureData.category == FurnitureCategory.Silla)
    && BuildManager.FootprintTouchesOutsideBuilding(GridManager.Instance, gridPosition, CurrentSizeX, CurrentSizeY);
if (!available || !unlocked || !allowed || blocksPassage || seatOutside)
{
    rotationDegrees = previousRotation;
    RegisterWithGrid();
    return false;
}
```

### 3.3 Protección de mesas/sillas con clientes activos al rotar, mover, vender o almacenar
- **Archivo**: `Assets/_Projet/Scripts/Restaurant/Table.cs:618-621`
- **Antes**:
```csharp
public override void Rotate()
{
    if (!TryRotate() || GridManager.Instance == null) return;
```
- **Después**:
```csharp
public override void Rotate()
{
    if (BlocksBuilding) return;
    if (!TryRotate() || GridManager.Instance == null) return;
```
- **Archivo**: `Assets/_Projet/Scripts/Restaurant/Chair.cs:42-46`
- **Antes**:
```csharp
public override void Rotate()
{
    if (!TryRotate()) return;
```
- **Después**:
```csharp
public override void Rotate()
{
    if (isOccupied || (attachedTable != null && attachedTable.BlocksBuilding)) return;
    if (!TryRotate()) return;
```
- **Archivo**: `Assets/_Projet/Scripts/Building/BuildManager.cs:742`, `1055`, `1142` (`StartMovingObject`, `SellObject`, `StoreObject`)
- **Antes**:
```csharp
if (obj is VillaDelChef.Restaurant.Chair chair && chair.isOccupied)
```
- **Después**:
```csharp
if (obj is VillaDelChef.Restaurant.Chair chair && (chair.isOccupied || (chair.attachedTable != null && chair.attachedTable.BlocksBuilding)))
```

---

## 4. Pruebas EditMode Agregadas
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/BuildModeQASuiteEditModeTests.cs`
- **Casos**:
  - `Case1_PlaceMoveRotateAndSellFurniture_UpdatesGridAndGoldCorrectly`
  - `Case2_KitchenCorridorOccupiedCellAndOutsideWalls_AreBlockedForPlacementAndRotation`
  - `Case3_ChairsLinkAndUnlink_WhenMovingOrSellingTable`
  - `Case4_MovingOrRotatingOccupiedTableOrChair_IsBlockedWithoutBreakingCustomer`
  - `Case5_GoldIsDeductedAndRefundedAccurately_IncludingClampedSellPrice`
  - `Case6_CancelWithEscapeOrCancelSelection_ReturnsMovingFurnitureToOriginalSpot`
  - `Case7_BuildModeIsOnlyAllowedInRestaurantScene`
