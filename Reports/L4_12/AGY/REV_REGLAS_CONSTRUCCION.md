# REV_REGLAS_CONSTRUCCION

## Alcance
- Revisión crítica de los cambios descritos en `Reports/L4_12/AGY/QA_REGLAS_CONSTRUCCION.md` sobre `BuildManager.cs`, `GridManager.cs` y `GridObject.cs`.
- Restricciones respetadas: sin Unity, sin git, sin tocar arte/escenas/QuestSO/SaveData/fórmulas, sin cambiar firmas públicas salvo impacto mínimo ya existente (no se cambiaron firmas), sin borrar archivos.
- Archivos editados por esta revisión: `Assets/_Projet/Scripts/Building/BuildManager.cs` y este informe. No se editó `GridManager.cs` ni `GridObject.cs` porque no se confirmó bug que requiriera cambio mínimo seguro en ellos.

## Verificaciones realizadas (código)

### 1) Carga de partida / starter / muebles iniciales (riesgo a)
- `SaveManager` no coloca muebles por grid; serializa `placedFurniture` y dispara `OnLoadGame` (`Save/SaveManager.cs`, listeners en `NotifyLoadGame`).
- `BuildManager.RestoreFromSave()` reconstruye snapshot con `CreateFunctionalFurniture()` + `Setup()` + `RegisterWithGrid()`; no llama a `UpdateGhostPosition()`, `TryPlaceObject()`, `IsAreaAvailable()`, `IsFurnitureAllowedInBuildingFootprint()` ni `BlocksRestrictedPassage()`.
- `PlaceStarterObject()`, `CreateStarterWorktop()` y `EnsureStarterDiningSet()` también usan creación/setup directo, no la validación interactiva de colocación.
- `EnsureSceneFurnitureRegistered()` registra objetos ya existentes en escena y recalcula grid/posición visual; no rechaza por footprint.
- Conclusión: **no confirmé regresión** de rechazo en carga de partida, starter layout o muebles iniciales por los nuevos checks. Los checks nuevos aplican a colocación/rotación interactiva (build/move/rotate), que es el objetivo.

### 2) Expansiones compradas (riesgo b)
- `ExpansionManager.ApplyExpansion()` desbloquea zonas con `GridManager.UnlockZoneArea(exp.gridBounds, exp.targetZone)` y para cocina usa `ExpandKitchenArea()`; en carga usa `LoadFromSaveData()` -> `ApplyExpansion(..., isPurchase:false)`.
- Zonas de expansiones del catálogo (`AssetDatabasePopulator`): `exp_terrace`=`Terrace (0,7,6,9)`, `exp_crops`=`Farming (0,16,12,3)`, `exp_crafting`=`Crafting (18,16,14,3)`, `exp_market`=`Market (26,0,6,16)`.
- El cambio de Antigravity bloqueaba `ZoneType.Market` en `IsFurnitureAllowedInBuildingFootprint()` para cualquier mueble sin `Market` en `allowedZones`. Eso bloqueaba también celdas de expansión `exp_market` (zona `Market`) aunque estuvieran desbloqueadas, porque esas celdas no están en `marketBounds` del strip comercial por defecto pero sí tienen `ZoneType.Market`.
- **Bug confirmado y corregido (mínimo)** en `BuildManager.IsFurnitureAllowedInBuildingFootprint()`:
  - Antes: rechazaba todo `ZoneType.Market` si `!allowsMarket`.
  - Ahora: rechaza solo el strip comercial por defecto (`grid.marketBounds.Contains(new Vector2Int(x,y))`) cuando `!allowsMarket`.
  - Efecto: mantiene la protección R18 contra colocar fuera de la huella en el strip comercial por defecto, pero no bloquea habitaciones de expansión con zona `Market` desbloqueadas fuera de `marketBounds`. Las validaciones normales (`IsAreaUnlocked` + `IsAreaInAllowedZones`) siguen aplicando.
- `Terrace/Farming/Crafting` no eran rechazados por el check nuevo (solo Exterior/Market), por lo que no se confirmó regresión en ellos por este cambio.
- Nota residual (no regresión de este cambio): `FootprintTouchesOutsideBuilding()` sigue rechazando `ZoneType.Market` para sillas/mesas (`IsSeatFurniture`) en cualquier celda Market; esto es comportamiento previo a esta revisión y no fue ampliado aquí. Si se desea permitir mesas/sillas en una futura sala Market, habría que revisarlo con caso de prueba dedicado.

### 3) Mover mueble ya colocado vs sus propias celdas / isStaticObstacle (riesgo c)
- `StartMovingObject()` desregistra el objeto (`obj.UnregisterFromGrid()`), lo desactiva y luego usa ghost/move con `movingObject` como ignore.
- `GridManager.ClearOccupancyForObject()` limpia `occupyingObject` solo si coincide y restaura `isWalkable = !isStaticObstacle`.
- `GridManager.IsAreaAvailable()` (nuevo check explícito) rechaza `isStaticObstacle`; esto es coherente porque las celdas de muros son static obstacles y ya eran no walkables. Un mueble movible no puede haber estado registrado en una celda static-obstacle válida; al mover, su origen queda libre por `ClearOccupancyForObject()` y la validación usa `ignoreObject` en checks de ocupante.
- `GridObject.TryRotate()` desregistra antes de probar la rotación y re-registra/restaura si falla.
- Conclusión: **no confirmé bug** de auto-colisión por `isStaticObstacle` al mover un mueble colocado. El cambio es defensivo y consistente con `RegisterWallObstacles()/BlockStaticWall()`.

### 4) Puerta interior de cocina (13,5)-(13,6) (riesgo d)
- `IsDiningDoorwayCell()` contempla `(13,5)-(13,7)` y el vano principal `(14..17,16..17)`.
- `BlocksRestrictedPassage()` ahora bloquea siempre `IsKitchenCentralCorridorCell()` (y=2..4 dentro de cocina) y solo bloquea doorway cuando `allowDoorways == false`.
- `UpdateGhostPosition()`, `TryPlaceObject()` y `GridObject.TryRotate()` pasan `allowDoorways: isDoor`.
- Resultado: objetos/estaciones no-door siguen bloqueados en `(13,5)-(13,7)`; una puerta (`KitchenModuleRules.IsDoor`) no queda bloqueada por el chequeo de doorway, pero sí quedaría bloqueada en corredor central si se intentara ahí. Esto coincide con R15.
- Conclusión: **no confirmé regresión** para la puerta interior/pasillo `(13,5)-(13,6)`.

## Riesgos revisados (pedido)

- (a) Carga/restore/starter no rechazados por los nuevos checks: **No confirmado (falso positivo de riesgo)**; rutas de carga no usan la validación interactiva.
- (b) Expansiones compradas permiten construir dentro: **Bug confirmado para `exp_market`** por rechazo de zona `Market` fuera del strip; **corregido mínimamente**. `exp_crops/exp_terrace/exp_crafting` sin regresión confirmada por este cambio.
- (c) Mover mueble no choca con sus propias celdas por `isStaticObstacle`: **No confirmado**.
- (d) Puerta interior (13,5)-(13,6) válida: **No confirmado** como regresión; lógica permite doorways solo para puertas y mantiene corredor bloqueado.

## Cambios aplicados
- `Assets/_Projet/Scripts/Building/BuildManager.cs`
  - `IsFurnitureAllowedInBuildingFootprint()`: se limita el rechazo de `ZoneType.Market` al `marketBounds` por defecto cuando el mueble no declara `Market`. Comentario actualizado para reflejar la intención.

## No hecho / pendiente (fuera de alcance seguro)
- No ejecuté Unity/Play/EditMode tests (prohibido por instrucción). Tampoco ejecuté precompila.
- No modifiqué `ReglasConstruccionEditModeTests.cs` (no está listado en la tarea). Recomendación de QA manual en Unity (Claude): cubrir caso `exp_market` desbloqueada con mueble sin `allowedZones` Market pero en bounds de expansión, y confirmar que strip `marketBounds` sigue bloqueado.
- No toqué `QuestSO.cs`, `SaveData.cs`, arte, escenas ni fórmulas.

## Estado
- Revisión completada con corrección mínima de 1 bug confirmado.
