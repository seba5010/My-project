# QA_CONSTRUIR — Modo Construcción en 02_Restaurant

## Alcance Revisado
- `Assets/_Projet/Scripts/Building/BuildManager.cs`
- `Assets/_Projet/Scripts/UI/BuildUI.cs`
- `Assets/_Projet/Scripts/Building/GridManager.cs`
- `Assets/_Projet/Scripts/Building/GridObject.cs`
- Referencias cruzadas de soporte: `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Restaurant/Chair.cs`, `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs`

---

## Bugs Confirmados y Corregidos

1. **Validez de colocación obsoleta (`isCurrentPosValid`) tras cancelar/colocar y falta de revalidación completa en `TryPlaceObject()`** (`BuildManager.cs`):
   - **Causa**: `CancelSelection()` (invocado también al finalizar `TryPlaceObject()`) limpiaba `selectedFurniture` y `movingObject`, pero no restablecía `isCurrentPosValid = false`. Además, `TryPlaceObject()` dependía de `isCurrentPosValid` sin revalidar `IsAreaAvailable`/`IsFloorPlacementAreaValid`, `IsAreaInAllowedZones`, `IsAreaUnlocked`, `IsFurnitureAllowedInBuildingFootprint` ni `FootprintTouchesOutsideBuilding`. Si se invocaba `TryPlaceObject()` tras una nueva selección antes de actualizar `UpdateHoverPosition` o tras un cambio de grilla/rotación, podía omitir validaciones de huella, muros o zona.
   - **Corrección**: Se extrajo `ValidatePlacementAt(Vector2Int, FurnitureSO, int, GridObject)` para unificar las validaciones de `UpdateGhostPosition()` y `TryPlaceObject()`, y se restableció `isCurrentPosValid = false` en `CancelSelection()`.

2. **Cambio de objetivo en movimiento sin cancelar el anterior en `StartMovingObject()`** (`BuildManager.cs`):
   - **Causa**: Si `movingObject` ya estaba activo (desregistrado de la grilla y con `SetActive(false)`) y se llamaba a `StartMovingObject(otroMueble)` sin pasar por `CancelSelection()`, el primer mueble quedaba oculto y sin celdas registradas. Además, no se ignoraba llamar `StartMovingObject(movingObject)` sobre el mismo objeto.
   - **Corrección**: Se agregó guardia `obj == movingObject` al inicio de `StartMovingObject()` y se invoca `CancelSelection()` cuando `movingObject != null` antes de iniciar el movimiento del nuevo objeto.

---

## Puntos Verificados sin Bugs Bloqueantes
- **Huella del restaurante, muros y puerta**: `GridManager.RegisterWallObstacles()` bloquea muros perimetrales (`x=7`, `x=24`, `y=0`, `y=16..17` salvo vano `14..17`) y `BuildManager.IsFurnitureAllowedInBuildingFootprint()` impide colocar fuera del edificio (`ZoneType.Exterior` y `ZoneType.Market`), permitiendo puertas solo en vanos.
- **Corredor central de cocina y puerta interior (R15)**: `BuildManager.BlocksRestrictedPassage()` bloquea `IsKitchenCentralCorridorCell` (`y = 2..4` dentro de `kitchenBounds`) e `IsDiningDoorwayCell` (`(13, 5..7)` y `(14..17, 15..17)`) para muebles no puerta, permitiendo puertas en `(13, 6)`.
- **Rotación sin eje Z y cambio de tamaño 2x1 (Regla 4.7)**: `GridObject.ApplyRotationVisuals()` y `BuildManager.UpdateGhostVisuals()` mantienen `transform.rotation = Quaternion.identity` y usan sprites direccionales/`flipX`. `GridObject.CurrentSizeX` y `CurrentSizeY` intercambian ancho y profundidad en `90°`/`270°`, y `GridObject.TryRotate()` revalida la nueva huella.
- **Venta y reembolso**: `BuildManager.SellObject()` calcula `Mathf.Clamp(sellPrice, 0, cost)`, desvincula sillas/soportes, limpia la ocupación en grilla (`UnregisterFromGrid()`) y destruye el objeto.
- **Vinculación/desvinculación de sillas (`AutoDetectAdjacentChairs`)**: `StartMovingObject()`, `TryPlaceObject()`, `CancelSelection()` y `ReevaluateChairsLeftBehindAfterTableMove()` mantienen sincronizadas las asociaciones `Table.chairs` y `Chair.attachedTable`.
- **Bloqueo fuera de `02_Restaurant` (R1 / R37)**: `BuildManager.IsBuildModeAllowedInScene()` restringe el modo construcción a `02_Restaurant` (y escenas temporales de test).

---

## Archivos Modificados / Creados
- Modificado: `Assets/_Projet/Scripts/Building/BuildManager.cs`
- Creado: `Assets/_Projet/Scripts/Core/Editor/ConstruirEditModeTests.cs`
- Creado: `Reports/L4_12/AGY/QA_CONSTRUIR.md`

---

## Pruebas EditMode Agregadas (`ConstruirEditModeTests.cs`)
- `Placement_BlocksOutsideFootprint_Walls_AndMainDoorway_AndResetsStaleValidity`
- `Placement_BlocksKitchenCorridor_AndInteriorDoorway_AllowsDoorAt13_6`
- `Rotation_UsesApplyRotationVisuals_NeverRotatesZ_AndSwaps2x1Footprint`
- `MoveAndCancel_RestoresOriginalCells_AndHandlesSwitchingMovingTarget`
- `Sell_RefundsClampedAmount_AndFreesRotatedCells`
- `MoveTableAndChair_LinksAndUnlinksChairsCorrectly`
- `BuildMode_BlockedOutsideRestaurantScene`

> Nota: Por restricción explícita de la tarea ("NO ejecutes Unity"), las pruebas no se ejecutaron en Unity Editor.
