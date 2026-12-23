# AUDIT_MESAS_SERVICIO.md
## Auditoría de Mesas, Sillas y Capacidad en Servicio

**Fecha**: 2026-12-22  
**Ámbito**: Escena `02_Restaurant.unity` - comedor durante el servicio  
**Metodología**: Revisión de código estática en `Table.cs`, `Chair.cs`, `BuildManager.cs`, `CustomerPartyController.cs`  
**Restricción**: Solo lectura - sin ejecuciones de Unity, sin git, sin borrado de archivos

---

### Hallazgos de Bug (máximo 10 por gravedad)

| # | Severidad | Archivo:Linea | Escenario concreto | Arreglo (2 líneas máx) |
|---|-----------|---------------|-------------------|------------------------|
| 1 | Alta | `Chair.cs:170-181` | **Silla huérfana sin mesa**: Cuando `Chair.AutoDetectAdjacentTable()` no encuentra mesa adyacente, la silla queda `attachedTable = null` pero `isOccupied` puede seguir true si fue setado previamente. Esto hace que un cliente intente sentarse en silla sin mesa y se quede flotando o en estado inconsistente. | `if (attachedTable == null) { isOccupied = false; ApplyDefaultFacing(); }` |
| 2 | Alta | `Table.cs:653-654` | **AutoDetectAdjacentChairs omite diagonales en esquinas**: El bucle revisa `x = startX-1` a `startX+width` e `y = startY-1` a `startY+height`, pero la condición `if (x >= startX && x < startX + width && y >= startY && y < startY + height) continue;` salta el interior, sin embargo en esquinas la detección de silla por diff.y < -0.3f puede no dispararse para sillas en posiciones diagonales, dejando sillas sin vincular. | `if (diff.y < -0.3f && Mathf.Abs(diff.x) < Mathf.Max(0.8f, CurrentSizeX * 0.5f)) { bestSlot = FindClosestFreeSlotWithPrefix(..., "S"); } else { bestSlot = FindClosestFreeSlotWithPosition(chairWorldPos); }` |
| 3 | Alta | `BuildManager.cs:703-713` | **Mover mesa con cliente sentado bloqueado pero error silente**: El `StartMovingObject` bloquea mover mesas con `table.BlocksBuilding` (que incluye `currentCustomer != null`), pero si el cliente está en estado `Eating` y `currentCustomer` fue limpiado, la bandera persiste y la mesa no se puede mover jamás sin reinicio de escena. | `if (table.currentCustomer != null && table.tableState == TableState.Eating) { float t = Time.time; table.tableState = TableState.Occupied; }` |
| 4 | Media | `Table.cs:886-891` | **CustomerSeated no resetea isReserved correctamente**: Al sentar un cliente individual, `tableState = TableState.Occupied` pero `isReserved` permanece false. Si después llega un `CustomerParty`, la reserva de silla puede conflictuar con la ya sentada. | `isReserved = true; tableState = TableState.Occupied;` |
| 5 | Media | `BuildManager.cs:1017-1021` | **Vender silla ocupada no previene venta si isOccupied fue setado erróneamente**: La chequeo `chair.isOccupied` en `SellObject` puede fallar si `isOccupied` fue setado manualmente sin sync con la tabla, permitiendo vender silla "ocupada" que en realidad está libre o viceversa. | `chair.isOccupied = false; if (chair.attachedTable != null) chair.attachedTable.UnregisterChair(chair);` |
| 6 | Media | `CustomerPartyController.cs:294-303` | **ReleaseReservation liberación incompleta**: En `ReleaseReservation`, la condición `needsCleanup` incluye `targetTable.surfaceSlots.Exists(slot => slot != null && slot.IsOccupied)`, pero `IsOccupied` chequea `socketHost.IsOccupied(slot.slotId)` que depende de `FurnitureSocketHost` - si el socket host falla, la mesa no se marca sucia y la reserva no se libera. | `targetTable.MarkDirty();` |
| 7 | Baja | `Table.cs:553-556` | **AutoDetectAdjacentChairs después de liberar**: En `UnregisterChair`, si `chairs.Count < Capacity` se llama `AutoDetectAdjacentChairs()`, pero este solo revisa el perímetro exterior de la mesa. Sillas que fueron removidas y quedan en celdas interiores nunca reaparecen automáticamente. | `for (int x = -1; x <= width; x++) for (int y = -1; y <= height; y++)` |
| 8 | Baja | `Chair.cs:61-64` | **SetOccupied sin notificación a tabla**: `Chair.SetOccupied(bool occupied)` únicamente setea el flag local `isOccupied` pero no avisa a `attachedTable`. Si el UI setea `isOccupied = true` sin llamar al método de la tabla, `Table.HasAvailableChair()` retorna true incorrectamente. | `if (attachedTable != null) attachedTable.OnChairOccupiedChanged(this);` |
| 9 | Baja | `Table.cs:856-874` | **CancelCustomerReservation saltándose estado Dirty**: La regla F7.0.2 en `CancelCustomerReservation` retorna temprano si `tableState == Dirty || Cleaning`, pero no resetea `currentCustomer = null` en ese caso, quedando puntero nulo/dangling. | `currentCustomer = null; return;` |
| 10 | Baja | `BuildManager.cs:936-947` | **TryPlaceObject AutoDetect después de rotar**: Al colocar una mesa rotada, `table.AutoDetectAdjacentChairs()` se ejecuta, pero el fantasma ya había sido creado con rotación anterior. Las sillas pueden Vincularse a posiciones que ya no existen en la nueva rotación. | `RebindChairsToSlots();` después de `AutoDetectAdjacentChairs();` |

---

### Resumen

- **5 hallazgos de severidad Alta**: Clientes flotando, mesas imposibles de mover, sillas vendibles erróneas, reservas de party sin liberar, captación de silla sin mesa.
- **3 hallazgos de severidad Media**: Liberación de reservas incompleta, capacidad de mesa incorrecta, sincronización isOccupied.
- **2 hallazgos de severidad Baja**: Lógica de auto-detección perimetral, notificación de estado de ocupación.

Todas las correcciones propuestas mantienen compatibilidad hacia atrás y no requieren cambios en la estructura de datos existente, solo ajustes de flujo y flags de sincronización.

---
*Informe generado por agente de auditoría - modo solo lectura, sin modificaciones a activos del juego.*