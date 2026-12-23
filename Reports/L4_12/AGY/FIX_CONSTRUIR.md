# Fix — Modo CONSTRUIR (hallazgos Alta 1-4)

**Fecha:** 2026-12-21  
**Alcance:** `BuildManager.cs` (+ test EditMode nuevo). Sin tocar arte, escenas, posiciones R15 ni prefabs.

## Hallazgos corregidos

### 1) Venta durante movimiento bloqueada no pierde el mueble
- **Problema:** `SellCurrentMovingObject()` limpiaba `movingObject`, selección, ghost y `restoreSupports` antes de llamar a `SellObject()`. Si `SellObject()` rechazaba la venta (mesón ocupado/bloqueado), el mueble quedaba oculto, fuera de grilla y sin estado de movimiento (perdido visualmente).
- **Fix:**
  - `SellObject(GridObject obj)` ahora devuelve `bool` (`false` en bloqueos, `true` en venta exitosa) para que el llamador conozca el resultado.
  - `SellCurrentMovingObject()` solo confirma la limpieza del estado de movimiento cuando la venta fue exitosa.
  - Si la venta se bloquea, llama a `CancelSelection()` para devolver el mueble a su posición/estado original.
  - Si había soportes/aparatos desmontados temporalmente por el movimiento (`restoreSupports.Count > 0`), se bloquea la venta con aviso claro y se restaura el mueble (previene huérfanos).

### 2) Mover un mesón con aparatos montados no los deja huérfanos
- **Problema:** al iniciar movimiento se desmontaban y recordaban soportes, pero al confirmar el traslado `TryPlaceObject()` hacía `restoreSupports.Clear()` sin remontar; los aparatos quedaban huérfanos (`AwaitingSurface`).
- **Fix:**
  - `TryPlaceObject()` ya no descarta `restoreSupports` al confirmar un movimiento.
  - Se agregó `RemountPendingSupportsIfAny()` (privado) que remonta los soportes pendientes después de colocar el host en su nueva posición.
  - La remontada es null-safe y con `try/catch` por soporte para no romper el flujo.

### 3) Almacenar un mesón con aparatos montados no los deja huérfanos
- **Problema:** `StoreObject()` no bloqueaba hosts con aparatos montados (a diferencia de `SellObject()`), desmontaba ocupantes y almacenaba el mesón dejando aparatos huérfanos.
- **Fix:**
  - `StoreObject()` ahora bloquea con aviso claro si es `KitchenWorkSurface` con `HasMounted` o con `FurnitureSocketHost` que tenga `HasMountedGridObjects()`.
  - También bloquea hosts `FurnitureSocketHost` no-worktop con objetos montados.
  - `StoreCurrentMovingObject()` bloquea y restaura si hay soportes pendientes de remontaje (`restoreSupports.Count > 0`) o si `StoreObject()` falla por cualquier validación, evitando pérdida del mueble.

### 4) Si falla recolocar un aparato de encimera, se restaura a su estado anterior
- **Problema:** `TryPlaceCountertop()` desmontaba/mutaba el aparato antes de intentar montar en el destino. Si `Mount`/`MountGridObject` fallaba durante un movimiento, el aparato quedaba desmontado, con estado mutado y sin volver a su host/posición/rotación anterior.
- **Fix:**
  - Antes de mutar se captura estado previo (`SurfaceHost`, slot, `SocketSurfaceHost`, slotId, `gridPosition`, `rotationDegrees`, `AwaitingSurface`).
  - Si el montaje falla y el objeto estaba siendo movido, se llama a `RestoreCountertopPreviousState(...)` (privado, null-safe) para desmontar cualquier estado temporal y remontar/restaurar al host/slot/posición/rotación/estado anterior.
  - Se limpia el estado de movimiento/ghost y se muestra aviso claro: “No se pudo colocar el aparato. Se restauró a su posición anterior.”.
  - El caso de compra nueva (no movimiento) mantiene el comportamiento anterior: reembolso + destrucción del objeto nuevo.

## Archivos modificados

- `Assets/_Projet/Scripts/Building/BuildManager.cs`
  - `SellObject` devuelve `bool` y añade guardas de host con objetos montados.
  - `SellCurrentMovingObject` restaura en venta bloqueada y bloquea con soportes pendientes.
  - `StoreObject` bloquea mesón/host con aparatos montados.
  - `StoreCurrentMovingObject` restaura en bloqueo/fallo y bloquea con soportes pendientes.
  - `TryPlaceObject` remonta soportes tras mover un host.
  - `TryPlaceCountertop` captura/restaura estado previo ante fallo de montaje.
  - Nuevos helpers privados: `RemountPendingSupportsIfAny()`, `RestoreCountertopPreviousState(...)`.

## Tests EditMode agregados

Archivo: `Assets/_Projet/Scripts/Core/Editor/BuildManagerMoveStoreSellEditModeTests.cs`

- `SellBlockedDuringMove_RestoresFurnitureToOriginalPlace` (issue 1)
- `MoveWorktopWithMountedAppliance_RemountsApplianceOnConfirm` (issue 2)
- `StoreWorktopWithMountedAppliance_IsBlockedWithoutOrphans` (issue 3)
- `FailedCountertopReposition_RestoresPreviousState` (issue 4)

Convenciones respetadas: miembros `public`, variables declaradas antes de uso, setup/teardown con limpieza de objetos creados y restauración de singletons.

## Verificación por grep (miembros)

Confirmados en `BuildManager.cs`: `public bool SellObject`, `SellCurrentMovingObject`, `StoreCurrentMovingObject`, `RemountPendingSupportsIfAny`, `RestoreCountertopPreviousState`, `wasMovingObject`, guardas `restoreSupports.Count > 0`, y llamada de restauración en `TryPlaceCountertop`.

Confirmados en test: los 4 métodos de prueba listados.

## Restricciones respetadas

- No se ejecutó Unity.
- No se usaron comandos git de modificación (`commit/push/reset/checkout/clean/stash/add`).
- No se borraron assets, no se instalaron paquetes, no se tocó arte ni escenas.
- No se modificaron posiciones R15 ni layout de cocina.
- Cambios mínimos y null-safe.
