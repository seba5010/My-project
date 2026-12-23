# FIX_CONSTRUIR3 — Guardar/vender con objetos apoyados (Villa del Chef)

## Resumen

Se ajustó `BuildManager` para volver al diseño intencional validado por tests existentes:

- **Guardar o vender una mesa / `FurnitureSocketHost` con objetos apoyados**: ya no se bloquea; la operación desmonta los ocupantes y los deja en estado `AwaitingSurface` dentro de `activeFurniture`, esperando una nueva superficie.
- **Guardar un mesón `KitchenWorkSurface` con aparatos montados**: ya no se bloquea; se desmontan los aparatos y quedan `AwaitingSurface` en `activeFurniture`.
- **Vender un mesón `KitchenWorkSurface` con aparatos montados**: se conserva el bloqueo (no se vende mientras tenga aparatos montados).

También se corrigió el flujo de mover/almacenar/vender mientras hay `restoreSupports` pendientes: en vez de bloquear, primero se remontan los soportes en la posición original y luego se aplica la operación normal. Si la operación falla, se mantiene la protección existente que restaura el mueble a su posición original (`CancelSelection()`).

## Archivos editados

- `Assets/_Projet/Scripts/Building/BuildManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/BuildManagerMoveStoreSellEditModeTests.cs`

## Cambios concretos (archivo:línea)

### `Assets/_Projet/Scripts/Building/BuildManager.cs`

- `SellObject` (`949`): se eliminó **solo** el bloqueo `else` de `FurnitureSocketHost` con objetos apoyados (`HasMountedGridObjects`) para mesas/muebles. Se conserva el bloqueo de venta de `KitchenWorkSurface` con aparatos montados (`953-963`).
- `StoreObject` (`1016`): se eliminaron los dos bloqueos nuevos:
  - bloqueo de `KitchenWorkSurface` con aparatos montados;
  - bloqueo `else` de `FurnitureSocketHost` con objetos apoyados.
  La operación sigue desmontando ocupantes antes de remover (`DetachOccupantsBeforeRemoval`) y conserva las validaciones de cocina/ocupación/estado ocupado (`1020-1058`).
- `StoreCurrentMovingObject` (`1111`): si hay `restoreSupports` pendientes, ahora llama `RemountPendingSupportsIfAny()` (`1119-1122`) y luego intenta `StoreObject`; si falla, conserva `CancelSelection()` (`1126-1130`).
- `SellCurrentMovingObject` (`1133`): si hay `restoreSupports` pendientes, ahora llama `RemountPendingSupportsIfAny()` (`1141-1144`) y luego intenta `SellObject`; si falla, conserva `CancelSelection()` (`1160-1163`). En éxito conserva la limpieza de estado/movimiento/ghost (`1148-1159`).

### `Assets/_Projet/Scripts/Core/Editor/BuildManagerMoveStoreSellEditModeTests.cs`

- Test ajustado `StoreWorktopWithMountedAppliance_DetachesAppliancesAndStoresWorktop` (`207`): ahora espera `stored == true`, mesón almacenado/removido, pendiente incrementado en inventario, y microondas desmontado (`SurfaceHost == null`), `AwaitingSurface == true`, presente en `activeFurniture` y sin padre.

## Coherencia con tests existentes solicitados

- `Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs` (`169`, `181`): venta y almacenaje de mesa con microondas montado siguen el patrón de desmontar y dejar `AwaitingSurface`.
- `Assets/_Projet/Scripts/Core/Editor/BuildAdjacencyEditModeTests.cs` (`239`): `StoreObject` de un mesón con microondas y cafetera puede devolver `true` y ambos quedan `AwaitingSurface`.
- `BuildManagerMoveStoreSellEditModeTests.cs` (`129` `SellBlockedDuringMove_RestoresFurnitureToOriginalPlace`) sigue siendo coherente: al remontar soportes antes de intentar vender un mesón con aparato montado, se mantiene el bloqueo de venta de mesón y la restauración completa al lugar original.

## Intacto (sin cambios funcionales)

- Movimiento de mesón con remontaje al confirmar (`TryPlaceObject` / flujo de movimiento existente).
- `TryPlaceCountertop` con restauración de estado previo.
- Reembolso limitado al costo (`SellObject`, `1011-1015`).
- Manejo de sillas al mover mesa (`StartMovingObject` / `CancelSelection` / `TryPlaceObject`).

## Validación

- No se ejecutó Unity (pedido explícito).
- No se ejecutaron tests en Editor/PlayMode.
- Revisión estática: no se agregaron `using` nuevos; los cambios usan APIs ya presentes en los archivos.
- Sin acciones prohibidas: sin git commit/push/reset/checkout/clean/stash/add, sin borrar archivos, sin instalar paquetes, sin tocar arte ni escenas.
