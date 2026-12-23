# FIX_MESAS.md

## Verificación de AUDIT_MESAS_SERVICIO.md

**Fecha**: 2026-12-22
**Ámbito**: `Table.cs`, `Chair.cs`, `BuildManager.cs`, `CustomerPartyController.cs` (sin ejecutar Unity)
**Método**: seguimiento de llamadores reales de cada flag/rama. Un hallazgo se considera CONFIRMADO solo si el escenario ocurre en el juego real sin modificar flags a mano. Los 10 hallazgos fueron FALSO.

| # | Hallazgo (resumen) | Veredicto | Evidencia (archivo:línea) | Qué cambié |
|---|---|---|---|---|
| 1 | Silla huérfana conserva `isOccupied = true` y deja al cliente flotando | **FALSO** | `Chair.cs:61-64` (único setter), `Table.cs:534-558` (`UnregisterChair` sin tocar ocupación), `BuildManager.cs:704-713` (mover mesa/silla bloqueado si ocupada), `CustomerController.cs:1083-1086`, `1219-1232`, `2572-2586` (todas las salidas liberan la silla) | Nada |
| 2 | `AutoDetectAdjacentChairs` omite diagonales en esquinas | **FALSO** | `Table.cs:644-651`: el bucle va de `startX-1` a `startX+width` y de `startY-1` a `startY+height`, incluyendo las 4 esquinas diagonales; solo salta el interior de la mesa. El arreglo propuesto pertenece a otro método (`RebindChairsToSlots`, `Table.cs:386-406`), que además ya tiene fallback al slot libre más cercano (`Table.cs:403-406`) | Nada |
| 3 | Mesa atascada en `Eating` sin `currentCustomer` y no se puede mover nunca | **FALSO** | `CustomerManager.cs:236-248` (`ConvertOrphanedEatingTablesToDirty` convierte exactamente ese caso a Dirty), `Table.cs:1523-1529` (`MarkDirty` limpia `currentCustomer`), `Table.cs:1577-1596` (`FinishCleaning` → Available), `CustomerController.cs:2579-2582`. Además el "arreglo" propuesto (`Eating → Occupied`) no desbloquea: `BlocksBuilding` (`Table.cs:756-759`) bloquea ambos estados. El bloqueo ya muestra aviso (`BuildManager.cs:704-708`) | Nada |
| 4 | `CustomerSeated` no deja `isReserved = true` y un Party puede conflictuar | **FALSO** | `Table.cs:886-891`: al sentarse pasa a `Occupied`; `Table.cs:790-801` (`CanAccommodateParty`) rechaza toda mesa con `tableState != Available`, así que un Party no puede reservarla. Forzar `isReserved = true` tras sentarse dejaría la flag puesta sin dueño que la libere | Nada |
| 5 | Se puede vender silla "ocupada" si `isOccupied` quedó desincronizado | **FALSO** | `BuildManager.cs:1017-1021`: el guard usa el mismo flag; no existe otra fuente de verdad. En producción solo `Chair.SetOccupied` (`Chair.cs:61-64`) escribe `isOccupied` (grep: la única asignación directa fuera de tests es esa). El escenario "seteado manualmente" no ocurre en el juego. El cambio propuesto (`isOccupied = false` antes del guard) anularía el propio guard | Nada |
| 6 | `ReleaseReservation` no libera la reserva si falla el socket host | **FALSO** | `CustomerPartyController.cs:300` llama a `CancelPartyReservation(this)` de forma incondicional, por lo que la reserva siempre se libera. La premisa es incorrecta: `Table.cs:44` `TableSurfaceSlot.IsOccupied` es una propiedad de campos (`placedDish != null || servingState != Empty`); el chequeo contra `FurnitureSocketHost` es otro método privado, `Table.cs:471-478` (`IsSlotTaken`), que no se usa aquí | Nada |
| 7 | Sillas removidas en celdas interiores nunca reaparecen tras `UnregisterChair` | **FALSO** | El arreglo propuesto es idéntico al bucle actual: `Table.cs:644` ya recorre `startX-1 .. startX+width` (offset -1..width). Las celdas interiores están ocupadas por la mesa (`GridObject.cs:159` registra la ocupación 2x2), así que una silla no puede existir ahí. El perímetro exterior ya se re-escanea en `Table.cs:553-556` | Nada |
| 8 | `SetOccupied` no notifica a la tabla | **FALSO** | No hace falta notificación: `Table.cs:761-773` (`HasAvailableChair`) y `Table.cs:790-801` leen directamente `chair.isOccupied`. El método `OnChairOccupiedChanged` que propone el arreglo no existe en el proyecto (grep sin coincidencias) | Nada |
| 9 | `CancelCustomerReservation` deja `currentCustomer` colgado en estado Dirty | **FALSO** | `Table.cs:863-870`: en la rama Dirty/Cleaning sí hace `currentCustomer = null` cuando coincide con el cliente; el guard previo (`Table.cs:860`) garantiza que no hay otro cliente que perder. Cubierto por pruebas: `SocialCastIntegrationTest.cs:346-352`, `MesasHuerfanasEditModeTests.cs:91-103` | Nada |
| 10 | `TryPlaceObject` auto-detecta sillas con rotación vieja del fantasma | **FALSO** | `BuildManager.cs:927-938`: primero `Setup(..., currentRotation)` (aplica rotación y posición final) y después `AutoDetectAdjacentChairs`; `RegisterChair` ya recompone los slots (`Table.cs:527-530`). El fantasma es un GameObject aparte (`BuildManager.cs:2260-2278`) que no interviene en el vínculo. El camino de mover mesa está cubierto por `BuildManagerSellRefundAndTableMoveEditModeTests.cs:160-253` | Nada |

## Conclusión

- **Confirmados**: 0
- **Falsos positivos**: 10
- **Archivos modificados**: ninguno (`Table.cs`, `Chair.cs`, `BuildManager.cs`, `CustomerPartyController.cs` intactos)

Ningún hallazgo describe un camino real del juego: dependen de flags modificados a mano, de métodos que no existen, o de premisas que no coinciden con el código actual. Las suites existentes (`SocialCastIntegrationTest`, `MesasHuerfanasEditModeTests`, `BuildManagerSellRefundAndTableMoveEditModeTests`) siguen cubriendo el comportamiento actual sin cambios.
