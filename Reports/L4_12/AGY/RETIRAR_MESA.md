# RETIRAR_MESA - Desvinculación de objetos apoyados al vender, almacenar o mover una superficie

- **Agente**: subq-savant (SubQ Savant 1.4 Free vía opencode)
- **Fecha**: 2026-12-17
- **Tarjeta**: `VDC-L4-10` (seguimiento de `Reports/Dispatch/OBS_PARA_L4-10.txt`)
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Unity / compilación / suite EditMode**: `NOT_RUN` (regla del brief: no ejecutar Unity; esta sesión no tiene terminal para compilar).

## 1. Problema heredado

`SuperficiesEditModeTests.RemovingTable_DetachesSurfaceObject` fallaba con:

> Al retirar la superficie el objeto debe desvincularse de su socket.

En `Reports/L4_12/LANZ/FIX_P37.md` §C3 la prueba se reescribió destruyendo primero el
`FurnitureSocketHost` a mano. Eso esconde el problema real: en el juego el mueble se retira
por una **ruta de `BuildManager`** (vender, guardar en almacén o mover), que destruye la
jerarquía completa del mueble, y `FurnitureSocketHost.OnDestroy` corre demasiado tarde para
rescatar al hijo (Unity ya destruyó el hijo antes de invocar el `OnDestroy` del padre).

Además, esa ruta real ni siquiera llegaba a destruir: `BuildManager` la **bloqueaba** con
"Retira primero los objetos de la mesa" (`HasSocketMountedGridObjects`).

## 2. Diseño actual encontrado (no inventado)

- `FurnitureSocketHost.Remove(...)` y `GridObject.ClearSocketSurface(markAwaiting: true)`
  ya definen el estado de un aparato desvinculado: `SocketSurfaceHost = null`,
  `SocketSurfaceSlotId = null` y `AwaitingSurface = true` para aparatos de cubierta
  (`Reports/L4_12/COCINA/SUPERFICIES.md` §1.1, §1.7 y `COCINA_CONTINUA.md` Parte 1.3).
- Un aparato `AwaitingSurface` no ocupa grilla (`GridObject.RegisterWithGrid`) y el jugador
  puede recogerlo en modo construcción (`TouchInputManager.HandleTap`/`HandleLongPress` →
  `BuildManager.StartMovingObject`); al cargar, `EnsureCountertopSupport` lo vuelve a montar.
- El inventario de muebles es `SaveData.pendingFurnitureToPlace`: ahí vuelve el mueble que se
  **almacena** (`BuildManager.StoreObject`). Los aparatos montados no son parte del mueble:
  no se venden ni se almacenan con él.
- Los **platos** (`DishInstance`) los administran `Table`/`DeliveryCounter` con persistencia
  dedicada: `Table.OnDestroy` → `ClearAllPlacedDishes` los limpia al vender/almacenar y, al
  mover la mesa, viajan con ella (no hay inventario de platos en runtime).
- La **panera** (`Panera_Center`) es un hijo de presentación que `Table` crea y apaga solo
  (`Table.cs`, `PaneraChildName`), no un ocupante de socket: no tiene identidad de inventario
  y se regenera con el servicio.

## 3. Cambios

### 3.1 `FurnitureSocketHost` - desvinculación previa a la retirada

`Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:661-697` (nuevo `DetachAllOccupants`):

- Recorre los slots ocupados, salta `DishInstance` (persistencia dedicada de Table/DeliveryCounter)
  y, para el resto: limpia el slot, llama `GridObject.ClearSocketSurface(markAwaiting)`,
  desemparenta a la raíz conservando la posición mundial y restaura props decorativos ocultos.
- Nunca destruye nada. Marca el save como sucio si desvinculó algo.
- `OnDestroy` se conserva intacto como mejor esfuerzo para destrucciones externas.

### 3.2 `GridObject` - estado de espera coherente

`Assets/_Projet/Scripts/Building/GridObject.cs:270-281` (`ClearSocketSurface`): el estado
`AwaitingSurface` se decide con `KitchenModuleRules.IsCounterAppliance` en vez de
`IsCountertop`. Cubre también procesador, molino y frascos, que solo pueden vivir apoyados
en una cubierta aunque no declaren `requiresWorkSurface` (mismo criterio que ya usa
`GridObject.Setup` y `KitchenWorkSurface.Mount` en VDC-L4-10).

### 3.3 `BuildManager` - la ruta real desvincula antes de destruir/mover

`Assets/_Projet/Scripts/Building/BuildManager.cs`:

- `StartMovingObject` (`:480-482`): tras las guardas, desvincula antes de ocultar/desplazar.
- `SellObject` (`:732-733`): desvincula antes de acreditar la venta y destruir.
- `StoreObject` (`:787-789`): desvincula antes de devolver el mueble al almacén.
- Nuevo helper privado `DetachSocketOccupantsBeforeRemoval` (`:836-847`): busca el
  `FurnitureSocketHost` del mueble y llama `DetachAllOccupants()`.
- Se mantiene `HasSocketMountedGridObjects` (`:829-834`) sin uso; no se borra API existente.
- La guarda de `KitchenWorkSurface.HasMounted` (aparatos de mesón montados por
  `KitchenWorkSurface`) se conserva a propósito: `BuildSystemEditModeTests.T9` fija ese
  contrato ("mesón con aparato montado no se puede vender") y queda fuera de este alcance.

La desvinculación ocurre **después** de las demás guardas (mesa ocupada, estación en uso...),
para no soltar objetos cuando la operación igualmente va a rechazarse.

## 4. Disposición final por tipo de objeto

| Ocupante | Al vender / almacenar / mover la superficie |
|---|---|
| `GridObject` (microondas, cafetera, procesador, molino, frascos) | Vive, se desemparenta y queda `AwaitingSurface = true`; el jugador puede recolocarlo en modo construcción o se re-monta al cargar. |
| `DishInstance` (platos servidos) | Sigue en el socket: `Table`/`DeliveryCounter` lo limpian al destruir la mesa (`ClearAllPlacedDishes`) o lo llevan consigo al moverla. |
| Props decorativos de socket (`SurfaceSlotItem`) | Se desemparentan y sobreviven; en mesas no persisten (limitación ya documentada en `SUPERFICIES.md` §7). |
| Panera (`Panera_Center`) | Hijo de presentación de `Table`; se apaga/regenera con el servicio, no se desvincula. |
| Mueble anfitrión | Venta: se destruye. Almacén: vuelve a `pendingFurnitureToPlace`. Movimiento: se recoloca con su identidad. |

## 5. Pruebas

`Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs` (categoría `VDC_SUPERFICIES`):

1. `RemovingTable_DetachesSurfaceObject` (`:154-178`): ahora usa la ruta real
   `BuildManager.SellObject(table)` con un microondas montado en `Center`. Verifica que la
   mesa desaparece, el microondas sigue vivo, sin padre, con `SocketSurfaceHost == null` y
   `AwaitingSurface == true`. Ya no se destruye el host a mano.
2. `StoringTable_DetachesSurfaceObject_AndReturnsTableToWarehouse` (`:180-215`): ruta real
   `BuildManager.StoreObject(table)`. Verifica lo anterior más que la mesa vuelve al
   inventario de pendientes (`GetPendingCount` +1) y limpia el pendiente al final.
3. `MovingTable_DetachesSurfaceObject_BeforeRelocating` (`:217-268`, nueva): ruta real
   `StartMovingObject(table)` + `TryPlaceObject()` en una grilla de prueba. Verifica que el
   objeto se desvincula antes de ocultar/mover la mesa, que la mesa se recoloca en la celda
   destino y que el objeto sigue vivo y sin re-emparentar.

`Unity EditMode: NOT_RUN`. Verificación estática: relectura completa del archivo de pruebas,
revisión de firmas usadas (`SellObject`, `StoreObject`, `StartMovingObject`,
`UpdateHoverPosition`, `TryPlaceObject`, `IsCurrentPosValid`, `GetPendingCount`,
`ConsumePendingFurniture`, `GridToWorld`, `WorldToGrid`) y balance de llaves / `#if`.

## 6. Supuestos

- Se mantiene el estado `AwaitingSurface` (no se devuelve el aparato a `pendingFurnitureToPlace`)
  porque es el contrato existente de desvinculación y el jugador puede recogerlo en modo
  construcción; devolverlo al almacén lo haría desaparecer del mundo sin una plaza donde
  re-montarlo.
- Los platos y la panera siguen siendo responsabilidad de `Table` según el diseño actual.
- En la prueba de movimiento, la celda destino efectiva es la que resulta de
  `WorldToGrid(GridToWorld(target))` (el hover se calcula desde el centro de la huella).

## 7. Pendientes

- Compilar y correr la suite EditMode completa (`SuperficiesEditModeTests`,
  `BuildSystemEditModeTests`, `BuildingTransactionsEditModeTests`,
  `BuildAdjacencyEditModeTests`, `KitchenContinuityEditModeTests`,
  `SurfaceSlotsSystemEditModeTests`, `TableSurfaceSlotsEditModeTests`).
- Si Dirección quiere que los aparatos desvinculados vuelvan al almacén en vez de quedar
  `AwaitingSurface`, es un cambio acotado en `DetachSocketOccupantsBeforeRemoval` (requiere
  decidir la plaza de re-montaje).
- Re-registrar ocupación de piso al desvincular un prop no-encimera (pendiente ya anotado en
  `COCINA_CONTINUA.md`).

## 8. Coordinación

No se tocaron `HUDController`, `TouchInputManager`, `QuestHUDTrackerUI`, `LevelUpModalUI`,
`DaySummaryUI`, `EconomySimulator`, comerciantes, `PlazaCompositionBuilderEditModeTests`,
`PlazaV3AndSectorsEditModeTests`, `EditModeSceneTestUtil`, escurreplatos /
`SeatCountertopProp` / `KitchenRunContinuity`, `DiningLayoutPlan` ni `QAGeometrico*`.
Sin cambios en escenas `.unity`, arte, `.meta`, `SaveData.cs`, ni operaciones de Git.
