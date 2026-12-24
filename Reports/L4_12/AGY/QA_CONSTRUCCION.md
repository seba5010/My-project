# QA_CONSTRUCCION — Revisión, Corrección y Pruebas del Modo Construcción (`02_Restaurant`)

## 1. Alcance Revisado
- `Assets/_Projet/Scripts/Building/BuildManager.cs`: compra, colocación, movimiento, rotación (`ApplyRotationVisuals` sin rotar `Transform`), venta/almacenamiento, corredor central de cocina (regla R15, filas `y = 2..4`), puertas del comedor, salas de expansión selladas, y persistencia (`PopulateSaveData` / `RestoreFromSave`).
- `Assets/_Projet/Scripts/Building/GridManager.cs`: ocupación (`SetOccupancy`, `ClearOccupancyForObject`, `IsAreaAvailable`, `IsAreaUnlocked`, `IsAreaInAllowedZones`).
- `Assets/_Projet/Scripts/Building/GridObject.cs`: `ApplyRotationVisuals` (`transform.rotation = Quaternion.identity`), `TryRotate`, `RegisterWithGrid`, `UnregisterFromGrid`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs`: catálogo, filtros, colapso durante colocación y barra contextual (`ALMACENAR`, `VENDER`, `CANCELAR`).
- `Assets/_Projet/Scripts/Restaurant/Table.cs` y `Assets/_Projet/Scripts/Restaurant/Chair.cs`: capacidad según tamaño (sección 4.6 de `AGENTS.md`: `1x1` = 2, `2x2` = 4, `3x2` = 6, `4x2` = 8), `AutoDetectAdjacentChairs` y `AutoDetectAdjacentTable`.

## 2. Hallazgos y Correcciones Aplicadas

### Bug 1 — Colocación/rotación de mobiliario sobre un cliente activo
- **Problema**: `BuildManager.UpdateGhostPosition`, `BuildManager.TryPlaceObject` y `GridObject.TryRotate` validaban ocupación de grilla (`GridManager.IsAreaAvailable`), pero no verificaban la presencia de `CustomerController` activos (sentados en su silla asignada o caminando/de pie en una celda libre del comedor) dentro de la huella objetivo.
- **Corrección**:
  - Se agregó `BuildManager.HasCustomerInFootprint(GridManager grid, int startX, int startY, int sizeX, int sizeY)` en `Assets/_Projet/Scripts/Building/BuildManager.cs` comprobando `grid.WorldToGrid(customer.transform.position)` y `customer.assignedChair.gridPosition`.
  - Se integró la validación para mobiliario no-piso en `BuildManager.UpdateGhostPosition`, `BuildManager.TryPlaceObject` y `GridObject.TryRotate` (`Assets/_Projet/Scripts/Building/GridObject.cs`).

### Bug 2 — `BuildManager.SellObject` al llamarse directamente sobre `movingObject`
- **Problema**: Si `SellObject(obj)` se invocaba directamente mientras `obj == movingObject` (fuera de `SellCurrentMovingObject()`), no limpiaba `movingObject`, `selectedFurniture`, `ghostPreviewInstance`, `restoreSupports` ni `movingTableOriginalChairs`, y al ser `Table` no recuperaba `movingTableOriginalChairs` para reevaluar las sillas liberadas.
- **Corrección**: En `BuildManager.SellObject` (`Assets/_Projet/Scripts/Building/BuildManager.cs`), se unificó el manejo de `movingObject == obj` de forma simétrica a `StoreObject`: toma `movingTableOriginalChairs` como lista de sillas liberadas antes de desvincular y limpia el estado de movimiento y el fantasma tras destruir el objeto.

### Bug 3 — Solapamiento de pisos multicelda en `IsFloorPlacementAreaValid`
- **Problema**: `BuildManager.IsFloorPlacementAreaValid` solo verificaba si `obj.gridPosition` caía dentro de `[origin, origin + size)`, omitiendo pisos existentes de tamaño mayor a `1x1` cuya celda origen estuviera fuera pero su huella se solapara.
- **Corrección**: Se reemplazó por comparación AABB completa usando `obj.CurrentSizeX` y `obj.CurrentSizeY` en `Assets/_Projet/Scripts/Building/BuildManager.cs`.

## 3. Controles Verificados sin Regresiones
- **Mueble encima de otro**: `GridManager.IsAreaAvailable` y `SetOccupancy` impiden el solapamiento.
- **Corredor central de cocina (`y = 2..4`, R15) y puertas (`(13,5..7)`, `(14..17,15..17)`)**: `BuildManager.BlocksRestrictedPassage` bloquea colocación, fantasma y rotación.
- **Salas de expansión selladas**: `GridManager.IsAreaAvailable` e `IsAreaUnlocked` rechazan celdas con `isUnlocked == false`.
- **Mesas/sillas con clientes sentados**: `Table.BlocksBuilding` y `Chair.isOccupied` bloquean `StartMovingObject`, `SellObject`, `StoreObject` y `Rotate()`.
- **Sillas al retirar/mover mesa**: `UnlinkAllChairs` + `ReevaluateReleasedChairs` + `ReevaluateChairsLeftBehindAfterTableMove` desvinculan y reevalúan el entorno limpiamente.
- **Rotación sin rotar `Transform` y persistencia**: `ApplyRotationVisuals` conserva `transform.rotation = Quaternion.identity` y `PopulateSaveData` / `RestoreFromSave` preservan `rotationDegrees`.

## 4. Pruebas EditMode Agregadas
- Archivo: `Assets/_Projet/Scripts/Core/Editor/ConstruccionFlujoEditModeTests.cs` (`[Category("QA_CONSTRUCCION")]`).
- Casos cubiertos:
  1. `CannotPlaceFurniture_OnOccupiedCell_Customer_Door_KitchenCorridor_OrSealedExpansion`
  2. `SeatedCustomer_BlocksMovingAndSellingTableOrChair`
  3. `SellFurniture_RefundsOnce_UnlinksChairs_AndClearsMovingState`
  4. `RotateWithApplyRotationVisuals_DoesNotRotateTransform_AndPersistsAcrossSaveRestore`
  5. `TableCapacity_MatchesFootprintRules_FromSection46`

## 5. Verificación de Compilación (`precompila.py`)
Comando ejecutado tras la última edición: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: `0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (116 archivos nuevos)`
- `Jugador-PC`: `0 errores (7 archivos nuevos)`
- `Jugador-Android`: `0 errores (7 archivos nuevos)`

*(Nota: No se ejecutó Unity Editor ni el Test Runner en tiempo de ejecución conforme a la restricción de la tarea.)*
