# QA_REGLAS_CONSTRUCCION

## 1. Alcance de la Revisión
Se auditaron en código las reglas de construcción de `AGENTS.md` sobre `BuildManager.cs`, `GridManager.cs`, `GridObject.cs`, `BuildUI.cs`, `Table.cs` y `Chair.cs`:
- **R15**: Corredor central de cocina libre (`y = 2, 3, 4` entre `x = 8..23`) y puerta interior `(13,5)-(13,6)` más pasillo `(13,7)` siempre libres.
- **R18**: No colocar nada fuera de la huella del restaurante ni sobre muros.
- **Sección 4.7**: Rotación visual sin girar el `Transform` (`ApplyRotationVisuals` con `flipX` y `transform.rotation == Quaternion.identity`).
- **Sección 4.6**: Sillas vinculadas a la mesa más cercana hasta su `Capacity` y desvinculadas al mover o vender la mesa.
- **R37**: Modo construcción permitido únicamente en `02_Restaurant`.
- **Integridad de grilla**: Mover o vender no deja celdas ocupadas fantasma.

---

## 2. Hallazgos y Correcciones Mínimas

### Bug 1 (Confirmado - R18): Muebles sin `allowedZones` podían colocarse fuera de la huella del restaurante
- **Dónde**: `BuildManager.UpdateGhostPosition` y `GridObject.TryRotate`.
- **Causa**: `FootprintTouchesOutsideBuilding` solo se validaba para `IsSeatFurniture` (`Mesa` / `Silla`). Como `GridManager.InitializeGrid()` inicializa las celdas `ZoneType.Exterior` y `ZoneType.Market` con `isUnlocked = true`, cualquier mueble (`Decoracion`, `Cocina`, `Piso`, etc.) con `allowedZones` vacío superaba `IsAreaInAllowedZones` y podía colocarse o rotarse hacia `Exterior`. Además, `GridManager.IsAreaAvailable` no comprobaba `cell.isStaticObstacle` de forma explícita.
- **Corrección**:
  - En `BuildManager.cs`: se añadió `IsFurnitureAllowedInBuildingFootprint(GridManager, FurnitureSO, Vector2Int, int, int)` para rechazar `ZoneType.Exterior` (salvo puertas en el vano `IsDiningDoorwayCell`) y `ZoneType.Market` sin declaración explícita en `allowedZones`, aplicándola en `UpdateGhostPosition`.
  - En `GridObject.cs`: `TryRotate` ahora valida `!BuildManager.IsFurnitureAllowedInBuildingFootprint(...)` además de `seatOutside`.
  - En `GridManager.cs`: `IsAreaAvailable` ahora rechaza explícitamente `cell.isStaticObstacle`.

### Bug 2 (Confirmado - R15): Puertas (`KitchenModuleRules.IsDoor`) omitían la protección del corredor central de cocina
- **Dónde**: `BuildManager.BlocksRestrictedPassage`, `BuildManager.UpdateGhostPosition`, `BuildManager.TryPlaceObject`, `GridObject.TryRotate`.
- **Causa**: Al usar `!isDoor && BlocksRestrictedPassage(...)`, un objeto puerta se saltaba tanto `IsDiningDoorwayCell` como `IsKitchenCentralCorridorCell`, permitiendo colocar o rotar una puerta dentro de las filas `y = 2, 3, 4` de la cocina.
- **Corrección**:
  - `BuildManager.BlocksRestrictedPassage(int startX, int startY, int sizeX, int sizeY, bool allowDoorways = false)` bloquea siempre `IsKitchenCentralCorridorCell` y solo permite `IsDiningDoorwayCell` cuando `allowDoorways == true`.
  - `UpdateGhostPosition`, `TryPlaceObject` y `GridObject.TryRotate` invocan `BlocksRestrictedPassage(..., allowDoorways: isDoor)`.

---

## 3. Reglas Verificadas sin Regresiones
- **Sección 4.7**: `GridObject.ApplyRotationVisuals` y `BuildManager.UpdateGhostVisuals` mantienen `transform.rotation = Quaternion.identity` y aplican `sr.flipX` vía `FurnitureSO.GetDirectionalSprite`. No existen rotaciones `Quaternion.Euler` en `Assets/_Projet/Scripts/Building/`.
- **Sección 4.6**: `Chair.AutoDetectAdjacentTable` ordena mesas candidatas por distancia al centro hasta `Capacity`; `BuildManager.StartMovingObject`, `TryPlaceObject`, `SellObject` y `StoreObject` llaman a `UnlinkAllChairs()` y reevalúan sillas liberadas (`ReevaluateChairsLeftBehindAfterTableMove` / `ReevaluateReleasedChairs`).
- **R37**: `BuildManager.IsBuildModeAllowedInScene` permite `02_Restaurant` (y escenas de prueba EditMode) y bloquea `05_Vicuna`, `04_ShopInterior`, `01_MainMenu`, `03_Prologue`.
- **Celdas fantasma**: `StartMovingObject`, `SellObject`, `StoreObject` y `GridObject.TryRotate` invocan `UnregisterFromGrid()` -> `GridManager.ClearOccupancyForObject`, liberando `occupyingObject` y restaurando `isWalkable = !isStaticObstacle`.

---

## 4. Pruebas EditMode y Precompilación
- **Archivo creado**: `Assets/_Projet/Scripts/Core/Editor/ReglasConstruccionEditModeTests.cs` (con `MockSaveManager` en memoria, sin `DontDestroyOnLoad`, sin bucles sin tope).
- **Casos cubiertos**:
  - `R15_KitchenCentralCorridorAndInteriorDoorway_RemainFree`
  - `R18_CannotPlaceOutsideRestaurantFootprintOrOnWalls`
  - `Section47_ApplyRotationVisuals_UsesFlipXWithoutRotatingTransform`
  - `Section46_ChairsLinkToNearestTableUpToCapacity_AndUnlinkOnMoveOrSell`
  - `R37_BuildModeAllowedOnlyIn02Restaurant`
  - `MovingAndSelling_LeaveNoPhantomOccupiedCells`
- **Validación `python Reports/Dispatch/precompila.py`**:
  - `Assembly-CSharp: 0 errores (7 archivos nuevos)`
  - `Assembly-CSharp-Editor: 0 errores (148 archivos nuevos)`
  - `Jugador-PC: 0 errores (7 archivos nuevos)`
  - `Jugador-Android: 0 errores (7 archivos nuevos)`
