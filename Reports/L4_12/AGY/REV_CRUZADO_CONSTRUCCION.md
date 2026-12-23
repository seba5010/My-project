# Revisión cruzada — Modo construcción (QA_MODO_CONSTRUCCION)

## Alcance
- Revisión de código (sin ejecución de Unity) de los cambios reportados en `Reports/L4_12/AGY/QA_MODO_CONSTRUCCION.md`.
- Archivos revisados: `Assets/_Projet/Scripts/Building/BuildManager.cs`, `Assets/_Projet/Scripts/Building/GridObject.cs`, `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Restaurant/Chair.cs`.
- Pruebas revisadas por compatibilidad: `Assets/_Projet/Scripts/Core/Editor/BuildSystemEditModeTests.cs`, `Assets/_Projet/Scripts/Core/Editor/BuildModeQASuiteEditModeTests.cs`.
- Restricciones respetadas: no Unity, no git, no borrados, no arte/escenas/SaveData/precios/tiempos, no `CropPlot`/`DaySummaryUI`/`MainMenuController`/`PrologueController`. No se modificó código de gameplay; no se detectaron bugs claros que justificaran cambio.

## Verificación de firmas/usos (antes de aceptar cambios)
- `FootprintTouchesExteriorZone` (nombre anterior): **sin referencias** en `Assets/_Projet/Scripts` (grep). El reemplazo por `FootprintTouchesOutsideBuilding` no rompe usos.
- `IsBuildModeAllowedInScene` / `IsBuildModeAllowedInActiveScene`: usos solo en `BuildManager.cs` y en `BuildModeQASuiteEditModeTests.cs` (esperado). `IsBuildModeAllowedInActiveScene` mantiene firma pública estática.

## 1) Bloqueo de construcción fuera de `02_Restaurant` (no rompe restaurante ni tests existentes)
- `BuildManager.IsBuildModeAllowedInScene` (`BuildManager.cs:246-254`) permite solo `ShopTransitionManager.RestaurantSceneName` (`"02_Restaurant"`, confirmado en `NPC/ShopTransitionManager.cs:20`) y retorna `true` para escena nula/vacía o `InitTestScene*` (compatibilidad EditMode).
- `IsBuildModeAllowedInActiveScene` (`BuildManager.cs:240-244`) delega a la nueva validación sin cambiar firma.
- Guardas aplicadas en puntos de entrada: `ToggleBuildMode`/`SetBuildMode` (`:256-281`), `SelectFurnitureToBuild` (`:456-459`), `StartMovingObject` (`:724-727`), `TryPlaceObject` (`:886-889`), `TryPlaceCountertop` (`:1921-1924`).
- Compatibilidad con pruebas existentes: `BuildSystemEditModeTests.cs` corre en InitTestScene EditMode y usa `SelectFurnitureToBuild`/`StartMovingObject`/`TryPlaceObject`/`CancelSelection`; la excepción InitTestScene evita falso bloqueo. No se observó dependencia rota.
- Nota no bloqueante (no cambiada): `SellObject`/`StoreObject` no tienen guarda de escena explícita, pero solo son alcanzables por flujo de build activo (el modo no puede habilitarse fuera de restaurante) y `StartMovingObject` ya está protegido.

## 2) Validación de zonas no impide colocar muebles válidos de comedor/cocina
- `FootprintTouchesOutsideBuilding` (`BuildManager.cs:435-447`) bloquea `ZoneType.Exterior` y `ZoneType.Market` (calle exterior). No bloquea zonas interiores de comedor/cocina.
- `UpdateGhostPosition` (`BuildManager.cs:833-839`) aplica esta restricción solo a asientos (`IsSeatFurniture`: mesa/silla). Muebles no-asiento siguen validados por `IsAreaAvailable` + `IsAreaInAllowedZones` + unlock + pasillo/ruta crítica, evitando sobre-bloqueo en cocina/comedor.
- `TryPlaceObject` mantiene la validación real por `isCurrentPosValid` (`:886-906`) y la seguridad de navegación para no-pisos/no-puertas; no se añadió rechazo extra que afecte colocaciones válidas.
- `GridObject.TryRotate()` (`GridObject.cs:223-235`) replica solo las comprobaciones necesarias (available/unlocked/allowed/passage/seatOutside). No añade nav-safety nueva; no introduce regresión sobre la lógica previa.
- Confirmado en código de grilla: `GridManager.IsAreaInAllowedZones` (`GridManager.cs:344-371`) retorna `true` con `allowedZones` vacías; por eso la guarda extra de asientos fuera del edificio es necesaria y está bien acotada.

## 3) Rotar/mover/vender silla o mesa ocupada no deja bloqueo permanente tras irse el cliente
- `Table.Rotate()` (`Table.cs:618-635`) bloquea solo cuando `BlocksBuilding` es true.
- `Chair.Rotate()` (`Chair.cs:42-48`) bloquea solo cuando `isOccupied` o la mesa adjunta está en `BlocksBuilding`.
- `BuildManager.StartMovingObject` (`BuildManager.cs:739-749`), `SellObject` (`:1052-1062`) y `StoreObject` (`:1128-1138`) bloquean silla ocupada o silla cuya mesa adjunta esté bloqueada.
- `BlocksBuilding` (`Table.cs:899-903`) es un estado calculado (no flag pegajoso) basado en estado actual: no-Available, dirty/cleaning/reserved/orderTakingReserved, cliente/party/órdenes/platos/surface slots ocupados o sillas ocupadas.
- El ciclo de liberación existente limpia esos estados: `ReleaseReservation` (`Table.cs:1028+`) libera reservas/clientes en casos normales; `FinishCleaning` (`Table.cs:1747-1768`) deja la mesa en `Available`, limpia reservas/flags/cliente/party/pedidos y marca dirty para guardado. Por tanto, al terminar la atención/limpieza la mesa/silla vuelve a ser movible/rotable/vendible; el cambio no introduce persistencia de bloqueo.
- Riesgo residual observado (no bug claro del cambio): la protección bloquea también mesas reservadas/sucias/en limpieza (por diseño de `BlocksBuilding`), lo cual es más conservador pero coherente y reversible por el flujo normal de limpieza/liberación.

## Casos de la QA revisados contra código
1. Colocar/mover/rotar/vender mueble: flujo base de `TryPlaceObject`/`StartMovingObject`/`RotateSelection`/`SellObject` intacto; pruebas existentes T1/T3-T6 siguen cubriendo ruta normal.
2. Corredor cocina (`y=2..4`, `x=8..23`), celda ocupada, fuera de muros: `BlocksRestrictedPassage` + `IsAreaAvailable` + `FootprintTouchesOutsideBuilding` + check en `TryRotate` cubren colocación y rotación.
3. Vínculo/desvínculo sillas al mover/quitar mesa: `StartMovingObject`/`SellObject`/`StoreObject`/`CancelSelection` conservan lógica de unlink/restore/reevaluate; no tocada por este fix.
4. Mesa/silla con clientes sentados: guardas consistentes en mover/rotar/vender/almacenar; `StartMovingObject` retorna antes de desactivar/desregistrar la mesa.
5. Descuento/reembolso: sin cambios en fórmulas/precios; `TryPlaceObject` y `SellObject` mantienen lógica previa.
6. Cancelar ESC/Atrás: `CancelSelection()` sigue restaurando estado de movimiento (cubierto por test existente T5 y nuevo Case6).
7. Construcción solo en `02_Restaurant`: validación estricta por nombre de escena con excepción InitTestScene.

## Conclusión
- **Sin bugs claros encontrados** en los 4 archivos revisados para los 3 riesgos solicitados.
- **No se aplicaron cambios de código** (solo esta revisión). Recomendación: ejecutar en Unity (por el usuario) `BuildSystemEditModeTests` y `VDC_QA_MODO_CONSTRUCCION` para confirmar en runtime/editor test runner.
