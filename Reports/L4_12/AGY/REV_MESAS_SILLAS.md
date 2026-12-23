# REV_MESAS_SILLAS — Revisión de mesas y sillas en modo construcción

- **Agente**: SubQ Savant 1.4 Free (opencode)
- **Fecha**: 2026-12-22
- **Alcance editado**: `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Restaurant/Chair.cs`, `Assets/_Projet/Scripts/Building/BuildManager.cs` y nueva suite `Assets/_Projet/Scripts/Building/Editor/RevMesasSillasEditModeTests.cs`.
- **Método**: lectura completa de `Table.cs`, `Chair.cs`, `GridObject.cs`, `GridManager.cs`, `BuildManager.cs`, `DiningLayoutPlan.cs` y de las suites existentes (`BuildAdjacencyEditModeTests`, `BuildManagerSellRefundAndTableMoveEditModeTests`, `BuildManagerMoveStoreSellEditModeTests`, `BuildGridAndPassageValidationEditModeTests`, `Qc07Qc04ServiceAndChairEditModeTests`, `TableSurfaceSlotsEditModeTests`, `UatP0RegressionTests`, `SuperficiesEditModeTests`). Cada hallazgo se siguió por sus llamadores reales antes de tocarlo.
- **Unity / compilación / suite EditMode**: `NOT_RUN` (regla del brief: Claude ejecuta Unity después). Verificación estática + simulación de los casos de prueba.
- **Reglas respetadas**: solo se editaron archivos del alcance permitido. No se tocaron `Workers/`, `ExpansionSign.cs`, arte, escenas, `.meta`, `SaveData.cs`, `QuestSO` ni fórmulas de precios/tiempos. Sin operaciones git destructivas.

---

## 1. Resumen por punto del checklist

| # | Punto solicitado | Veredicto | Evidencia |
|---|---|---|---|
| 1 | Capacidad por tamaño (1x1 ≤ 2, 2x2 ≤ 4, larga 6-8) | **Bug real corregido (tope físico)** | `Table.cs:133-150`; `FurnitureSO.cs:71` (default 4) |
| 2 | `AutoDetectAdjacentChairs` al colocar/mover/rotar/vender | **Bugs reales corregidos** (desvincular re-adoptaba la misma silla; vender no reevaluaba; rotar no re-escaneaba) | `Table.cs:656-685`, `Table.cs:756-803`, `Table.cs:620-624`, `Chair.cs:42-49`, `BuildManager.cs:986-1071`, `BuildManager.cs:1192-1231` |
| 3 | Sin sillas vinculadas a dos mesas | **Bug real corregido** (misma causa: re-adopción en `UnregisterChair`/`RebindChairsToSlots`) | `Table.cs:356-376`, `Table.cs:656-685` |
| 4 | Sin sillas huérfanas tras vender | **Bug real corregido** (venta directa y venta de mesa en movimiento) | `BuildManager.cs:1023-1034`, `1062-1071`, `1207-1225` |
| 5 | `Chair.UpdateChairFacing` orienta sin rotar el transform en Z | **Correcto, sin cambio** | `Chair.cs:84-106`; `GridObject.cs:93-118` |
| 6 | No colocar sobre el corredor de cocina (y=2,3,4) | **Correcto, sin cambio** | `BuildManager.cs:25-26`, `388-408`, `821`; prueba `T11` |
| 7 | No colocar fuera del restaurante | **Correcto para los SO reales; hueco latente cerrado para Mesa/Silla** | `GridManager.cs:344-384`; `table_wood.asset:44`; `BuildManager.cs:423-440`, `824`; prueba `T11` |
| 8 | Vender devuelve el monto correcto una vez | **Correcto, sin cambio** | `BuildManager.cs:1040-1054`; prueba `T06` |
| 9 | Mover mesa ocupada no deja clientes flotando ni mesa reservada | **Correcto, sin cambio** | `BuildManager.cs:703-713`; `Table.cs:887-900` (`BlocksBuilding`); prueba `T07` |
| 10 | Registro estático de mesas activas correcto al mover/vender | **Correcto, sin cambio** | `Table.cs:491-590`; prueba `T12` |

---

## 2. Correcciones aplicadas

### C1 · Capacidad de mesa podía exceder la huella física

- **Archivo:línea**: `Assets/_Projet/Scripts/Restaurant/Table.cs:133-150` (antes `133-148`).
- **Escenario**: `Capacity` devolvía `furnitureData.maxDinersCapacity` sin compararlo con la huella. `FurnitureSO.maxDinersCapacity` tiene default **4** (`FurnitureSO.cs:71`), así que cualquier mesa 1x1 creada sin declararlo explícitamente podía sentar 4 personas (el contrato de `AGENTS.md` 4.6 y el tooltip del propio campo dicen 1-2). En mesas largas 3x2/4x2 el default 4 también quedaba por debajo del rango esperado si el SO no lo declaraba.
- **Arreglo**: `footprintMax = (1x1) ? 2 : max(2, w*h)` y `Capacity = min(maxDinersCapacity, footprintMax)` cuando el SO declara valor; fallback `footprintMax`. Un valor menor declarado (mesa íntima, bistró con 1 silla) se conserva; el dato del SO ya no puede exceder la huella.
- **No corregido (documentado)**: no existe ningún `FurnitureSO` 3x2/4x2 en `Resources/Furniture`; si se crea uno, debe declarar `maxDinersCapacity = 6..8` porque el default 4 queda por debajo. Es un dato de asset, fuera de los archivos permitidos.

### C2 · Desvincular una silla la re-adoptaba en la misma operación

- **Archivo:línea**: `Table.cs:656-685` (`UnregisterChair`), `Table.cs:756-803` (`AutoDetectAdjacentChairs`), `Table.cs:356-376` (`RebindChairsToSlots`).
- **Escenario real**: al mover/vender/guardar una silla, `BuildManager.StartMovingObject/SellObject/StoreObject` llaman `attachedTable.UnregisterChair(chair)`. El método quitaba la silla de la lista y acto seguido llamaba `AutoDetectAdjacentChairs()`; como la silla aún ocupaba su celda en la grilla y ya tenía `attachedTable = null`, la mesa la **volvía a vincular**. En el comedor serializado (sillas hijas del transform de la mesa, `DiningLayoutPlan`), antes era peor: `RebindChairsToSlots()` adoptaba la silla desde `GetComponentsInChildren<Chair>()` **antes** de desparentarla. Resultado: al confirmar el movimiento, `Chair.Setup → AutoDetectAdjacentTable` retornaba temprano (`attachedTable.chairs.Contains(this)`) y la silla quedaba ligada a la mesa vieja estando lejos, o podía terminar en dos listas al restaurar.
- **Arreglo**:
  1. `AutoDetectAdjacentChairs(Chair excludeChair = null)` ignora explícitamente la silla que se está desvinculando (`Table.cs:756-803`).
  2. `UnregisterChair` desparenta **antes** de `RebindChairsToSlots()` y llama `AutoDetectAdjacentChairs(chair)` (`Table.cs:656-685`).
  3. La adopción de sillas hijas de `RebindChairsToSlots` ya no toma sillas en destrucción, ni sillas de otra mesa, y respeta `Capacity` (`Table.cs:356-376`).

### C3 · Rotar mesa/silla no recalculaba adyacencia ni orientación

- **Archivo:línea**: `Table.cs:620-624` (nuevo `override Rotate`), `Chair.cs:42-49` (nuevo `override Rotate`).
- **Escenario**: `GridObject.TryRotate()` cambia la huella (3x2 ↔ 2x3) o el visual de la silla, pero no re-escanea sillas adyacentes ni re-orienta la silla hacia su mesa. En el modo construcción real la rotación del fantasma ya se resolvía en `TryPlaceObject → Setup → AutoDetect...` (por eso no hay bug en el flujo de colocación), pero la API de rotación directa de un mueble ya colocado dejaba la mesa/silla inconsistente.
- **Arreglo**: tras un `TryRotate()` exitoso, la mesa re-ejecuta `AutoDetectAdjacentChairs()` y la silla se re-orienta hacia su mesa (`UpdateChairFacing`) o reevalúa su entorno.

### C4 · Vender una mesa dejaba sus sillas huérfanas

- **Archivo:línea**: `BuildManager.cs:986-1071` (`SellObject` + nuevo `ReevaluateReleasedChairs`), `BuildManager.cs:1192-1231` (`SellCurrentMovingObject`).
- **Escenario**: `SellObject(table)` hacía `UnlinkAllChairs()` y destruía la mesa, pero las sillas liberadas no volvían a evaluar su entorno: quedaban con `attachedTable = null` aunque hubiera otra mesa adyacente con capacidad. En el caso de vender una mesa **en movimiento**, las sillas ya estaban desvinculadas desde `StartMovingObject` y vivían en `movingTableOriginalChairs`; la venta limpiaba esa lista sin reevaluarlas.
- **Arreglo**: se captura la lista de sillas liberadas y, después de `obj.UnregisterFromGrid()` + eliminación del mueble, cada silla válida ejecuta `AutoDetectAdjacentTable()` (se re-vincula a otra mesa o recupera orientación por defecto). Igual en la venta de la mesa en movimiento, antes de descartar `movingTableOriginalChairs`.

### C5 · Mesa/Silla con `allowedZones` vacío podía colocarse en el vacío exterior

- **Archivo:línea**: `BuildManager.cs:423-440` (`IsSeatFurniture`, `FootprintTouchesExteriorZone`), `BuildManager.cs:824` (`UpdateGhostPosition`).
- **Escenario**: `GridManager.IsAreaInAllowedZones` devuelve `true` cuando la lista está vacía (`GridManager.cs:346`). Varios `FurnitureSO` tienen `allowedZones` vacío (plantas decorativas) y `RestaurantBootstrap` crea un `tableSO` de respaldo sin zonas si falta el recurso (`RestaurantBootstrap.cs:1169-1181`). En `02_Restaurant` toda celda fuera de las salas es `ZoneType.Exterior` (vacío negro, R37), así que una mesa o silla sin zonas podía colocarse fuera del edificio.
- **Arreglo**: para `FurnitureCategory.Mesa`/`Silla` se rechaza cualquier huella que toque `ZoneType.Exterior`, independientemente de `allowedZones`. Las habitaciones de expansión usan zonas propias (`Terrace`, `Market`, `Crafting`, `Farming`), por lo que siguen permitidas; `crop_plot` (Sembradero) no se ve afectado.

---

## 3. Verificado sin hallazgo (falsos positivos / contratos ya cubiertos)

| Punto | Evidencia | Por qué no se cambió |
|---|---|---|
| `Chair.UpdateChairFacing` rota en Z | `Chair.cs:84-106`; `GridObject.cs:93-118` | Solo calcula 0/90/180/270 y llama `ApplyRotationVisuals`, que cambia sprite/`flipX` y fuerza `transform.rotation = Quaternion.identity`. La prueba `T08` lo valida en las 4 orientaciones. |
| Colocación en corredor central de cocina | `BuildManager.cs:25-26`, `388-408`, `798-799`; `ValidateNavigationSafety` (`2336-2447`) | `BlocksRestrictedPassage` cubre toda la huella y aplica también a sillas (no a pisos/puertas). Ya existía `BuildGridAndPassageValidationEditModeTests.KitchenCentralCorridor_Y2ThroughY4...`; se añadió `T11`. |
| Colocación fuera del restaurante (SO reales) | `GridManager.IsAreaInAllowedZones` (`344-371`), `IsAreaUnlocked` (`373-384`); `table_wood`/`chair_wood` permiten solo `Dining + Terrace` | Las mesas y sillas canónicas no pueden salir del comedor/terraza interior. El hueco latente para SO sin zonas se cerró en C5. `T11` verifica ambos casos. |
| Reembolso de venta | `BuildManager.cs:1040-1054` | `refund = Clamp(sellPrice, 0, cost)` se acredita una sola vez y la venta doble no es posible (el objeto se elimina y `SellObject` retorna false). `T06` verifica compra, venta única y segunda venta nula. |
| Vender no es doble por estar en movimiento | `BuildManager.cs:1192-1231` | `SellCurrentMovingObject` limpia `movingObject` tras la venta y no invoca `CancelSelection` (que restauraría el mueble). |
| Mover mesa ocupada/reservada | `BuildManager.cs:703-713`; `Table.BlocksBuilding` (`888-899`) | `BlocksBuilding` cubre cliente, party, reserva, limpieza, toma de orden, pedidos, platos y slots ocupados; la silla ocupada siempre acompaña una reserva/servicio activo. `T07` verifica que la mesa conserva reserva y celda. |
| Registro estático de mesas activas | `Table.cs:491-590` (`OnEnable`/`OnDisable`/`OnDestroy`, poda de nulos e inactivas, fallback `FindObjectsByType`) | Al mover: `SetActive(false)` desregistra y al colocar/cancelar `OnEnable` re-registra. Al vender: `OnDestroy` desregistra. `T12` lo recorre completo. |
| `AutoDetectAdjacentChairs` omite diagonales en esquinas | `Table.cs:768-803` (bucle `startX-1 .. startX+width`, `startY-1 .. startY+height` saltando solo el interior) | Ya estaba correcto (coincide con el veredicto de `FIX_MESAS.md` §2). Sin cambio. |
| Rotación del fantasma al colocar | `BuildManager.cs:846-984` (primero `Setup(..., currentRotation)` y después `AutoDetect...`) | No hay bug en el flujo de colocación/movimiento. La corrección C3 es para la API de rotación directa del mueble ya colocado. |

---

## 4. Pruebas EditMode añadidas

Archivo nuevo: `Assets/_Projet/Scripts/Building/Editor/RevMesasSillasEditModeTests.cs` (categoría `VDC_L4_12_REV_MESAS_SILLAS`). Se ubicó bajo `Building/` porque `Core/Editor/` no está en el alcance permitido de esta tarea.

| Prueba | Qué fija |
|---|---|
| `T01_Capacity_NeverExceedsFootprint_AndKeepsSmallerDeclaredValue` | 1x1 con 4 declarado → 2; 2x2 con 8 → 4; valor menor se respeta; 3x2 → 6; 4x2 → 8. |
| `T02_UnregisterChair_DoesNotReAdoptTheSameChair` | Silla hija del transform de la mesa: al desvincular no se re-adopta ni queda en la lista. |
| `T03_MoveChair_ReleasesOldTable_AndLinksAtDestination` | Mover una silla la libera de A y la vincula a B en la celda destino. |
| `T04_SellTable_ReevaluatesReleasedChairs` | Al vender A, su silla se re-vincula a B. |
| `T05_SellMovingTable_ReevaluatesChairsUnlinkedAtMoveStart` | Al vender A en movimiento, las sillas guardadas en `movingTableOriginalChairs` se reevalúan. |
| `T06_SellRefund_IsCreditedExactlyOnce` | Compra descuenta, venta acredita `sellPrice` una vez, segunda venta no acredita. |
| `T07_StartMovingTableWithCustomer_IsRejectedAndKeepsReservation` | Mover mesa reservada/ocupada se rechaza sin alterar reserva ni ocupación. |
| `T08_ChairFacing_SwapsVisualsWithoutRotatingTransform` | 4 orientaciones correctas y `transform.rotation == identity`. |
| `T09_RotateTable_RelinksChairThatBecomesAdjacent` | Rotar 3x2 → 2x3 vincula la silla que pasa a ser adyacente. |
| `T10_RotateChair_RefacesAttachedTable` | Rotar una silla vinculada la re-orienta hacia su mesa. |
| `T11_KitchenCorridorAndExterior_RejectTablesAndChairs` | Corredor y=2..4 rechaza mesas y sillas; zona exterior rechaza (con y sin `allowedZones`); comedor libre acepta. |
| `T12_ActiveTablesRegistry_TracksMoveAndSell` | Registro contiene al colocar, sale al mover, vuelve al cancelar/colocar y sale al vender. |

---

## 5. Pendientes / observaciones no corregidas

1. **`StoreObject` / `StoreCurrentMovingObject`**: tienen el mismo patrón de sillas huérfanas que la venta (desvinculan y no reevalúan). No se tocó porque el checklist solo pide venta (`vender`); el arreglo sería reutilizar `ReevaluateReleasedChairs` en esas dos rutas.
2. **SO de mesas largas**: no existe ningún `FurnitureSO` 3x2/4x2 hoy; si se crea, debe declarar `maxDinersCapacity` 6-8 (el default 4 queda por debajo del contrato 4.6).
3. **Rotación directa de un mueble**: la API `GridObject.Rotate()` no está cableada a la UI de construcción (la UI rota el fantasma con `RotateSelection`). Las correcciones C3 cubren la API por si se cablea, pero no cambian el flujo actual. Al rotar una mesa no se podan sillas que dejen de ser adyacentes: hoy no es alcanzable desde el juego y podarlo requeriría decidir si se desvinculan o se reubican.
4. **Sillas y `blocksWalkability`**: las sillas registran ocupación con `blocksWalkability = true` aunque sus colliders sean triggers. No se alteró porque cambiar el pathfinding queda fuera del alcance y podría afectar la navegación del restaurante; se documenta como decisión existente.
5. **Decoraciones con `allowedZones` vacío** (plantas, Tuliluffy) siguen pudiendo colocarse en celdas `Exterior`: no se restringió globalmente porque `crop_plot` declara `Exterior` legítimamente y el alcance de esta revisión es mesas/sillas (C5 solo aplica a `Mesa`/`Silla`).

---

## 6. Limitaciones

- No se ejecutó Unity ni la suite EditMode (regla del brief). La verificación es lectura de código y simulación de cada caso de prueba; queda pendiente que Claude compile y corra `VDC_L4_12_REV_MESAS_SILLAS` junto con las suites existentes de construcción.
- No se pudieron inspeccionar escenas `.unity` en ejecución; los hallazgos de escena se apoyan en `DiningLayoutPlan`/`RestaurantSceneSetupEditor` (sillas hijas de mesas) y en la documentación del proyecto.
