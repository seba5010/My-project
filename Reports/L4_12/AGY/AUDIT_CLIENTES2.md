# Auditoría de flujo de clientes (L4-12 / AGY)

**Fecha:** 2026-12-21  
**Alcance (solo lectura):** `CustomerManager.cs`, `CustomerController.cs`, `CustomerPartyController.cs`, `Table.cs`, `Chair.cs`, `OrderBoardService.cs`, `RestaurantOperatingManager.cs`.  
**Restricciones respetadas:** no se ejecutó Unity; no se modificó ningún archivo salvo este informe; no se usaron comandos git destructivos ni de commit/push.  
**Nota de contexto (audit previa descartada):** no se repiten hallazgos ya invalidados (paciencia sí baja; `Table.CancelCustomerReservation` deja mesa sucia a propósito en rama sucia; `OnReturnToPool` limpia pedido/estado).

## Resumen ejecutivo

- **Hallazgos demostrables:** 2.
- **Riesgos pedidos y no demostrados con evidencia de bug:** generación con restaurante cerrado, doble pago, propina con paciencia en cero, grupo sentado en mesa con menos sillas que miembros, cancelación de grupo sin liberar sillas.
- **Limitación:** auditoría estática por lectura de código; no se ejecutaron pruebas en Play Mode.

## Método (trazabilidad usada)

Se siguió la máquina de estados real de `CustomerController` (`CustomerState`: `Entering, FindingTable, WalkingToTable, DecidingOrder, WaitingForOrderTaking, WaitingForFood, Eating, Paying, Leaving`, líneas 19-30) y los puntos de transición/cleanup en `Table` y `CustomerPartyController`.

---

## Hallazgos demostrables

### H1 — Reversión de estado por ventana entre confirmación externa de comanda y la corrutina (puede devolver a `WaitingForFood` un plato ya entregado)

**Severidad:** Alta (desincroniza entrega/consumo/pago; puede terminar en timeout y salida enojada tras haber recibido plato).  
**Tipo:** transición/race de corrutina + estado mutable compartido.

#### Líneas que lo demuestran

- `CustomerController.ConfirmOrderTaken` (llamada externa por jugador/trabajador/mesa) pone el estado en espera y marca `orderTaken`, pero **no** registra la orden en mesa ni publica `OnCustomerOrdered`:
  - `2371-2424`: valida estado (`2373-2374`), marca `orderTaken = true` (`2382`), fuerza `currentState = CustomerState.WaitingForFood` (`2383`), dispara `GameEvents.TriggerOrderTaken(...)` (`2422`) y retorna.
- La corrutina `OrderAndEatRoutine` espera la confirmación con `yield return null` (ventana de al menos 1 frame):
  - `1388-1392`: `while (!orderTaken && currentState == CustomerState.WaitingForOrderTaking ...) { orderTakingTimer += Time.deltaTime; yield return null; }`
- Tras salir del while, la corrutina asume que aún debe registrar/setup de espera y **reescribe** estado/paciencia/evento:
  - `1400-1404`: `assignedTable.RegisterDinerOrder(this, orderedDish);` y `currentState = CustomerState.WaitingForFood;`
  - `1406-1413`: recalcula `maxPatience/currentPatience` y `patienceTimeoutHandled=false`.
  - `1415-1422`: muestra burbuja, llama `PublishOrderEventOnce()` y resetea diálogo idle.
  - `1425`: recién entonces inicia `WaitEatPayAndLeave(...)`.
- `ReceiveDishFrom` acepta la entrega mientras el estado esté en `WaitingForFood` y pasa a `Eating` inmediatamente:
  - `2296-2302`: rechaza si no está en `WaitingForFood`.
  - `2322-2342`: asigna `personalDish`, coloca plato en mesa, oculta burbuja, `currentState = CustomerState.Eating`.
  - `2343-2359`: dispara aceptación/completa episodio/dispara diálogo de servido y retorna `true`.
- `Table.PlaceDish` acepta colocar plato aunque no haya pedido pendiente registrado (caso de ventana sin `RegisterDinerOrder`):
  - `1014-1038`: si hay `pendingDinerOrders` intenta matchear y si no matchea devuelve; si no hay pedidos pendientes no entra al bloque de rechazo.
  - `1082-1098`: con `pendingDinerOrders` vacíos termina en `tableState = TableState.Eating` (`1093-1098`).
- El loop de espera/pago solo funciona cuando arranca `WaitEatPayAndLeave`; este no se inicia en `ReceiveDishFrom`:
  - `1477-1481`: espera mientras `currentState == CustomerState.WaitingForFood`.
  - `1593-1779`: pago/servicio exitoso ocurre dentro de esta corrutina.

#### Recorrido paso a paso (estado)

1. **`DecidingOrder`** (`1278`) → muestra burbuja y selecciona plato (`1279-1377`).
2. **`WaitingForOrderTaking`** (`1380-1386`) → corrutina queda suspendida en `yield return null` (`1388-1392`).
3. Jugador/ayudante confirma desde fuera (`Interact`/`Table.TakePendingOrderManual`/worker): `ConfirmOrderTaken` pasa a **`WaitingForFood`** (`2383`) y retorna, pero la corrutina aún no continuó.
4. En esa ventana, una entrega válida llama `ReceiveDishFrom`: pasa a **`Eating`** (`2342`), coloca plato (`2324-2327`), dispara `DishAccepted` (`2343`).
5. La corrutina `OrderAndEatRoutine` reanuda: registra orden (`1400-1403`), **sobrescribe** a **`WaitingForFood`** (`1412`), reinicia paciencia (`1406-1411`), publica orden (`1421`) y entra a `WaitEatPayAndLeave` (`1425`).
6. `WaitEatPayAndLeave` ve `WaitingForFood` y empieza a descontar paciencia (`1481-1484`); el cliente ya tiene plato entregado/colocado, pero el flujo de “comer/pagar” no se reactivó por esta entrega.
7. Resultado demostrable: el cliente queda esperando de nuevo hasta timeout → `GameEvents.TriggerCustomerServed(this,false)` (`1511`), penaliza reputación (`1500-1503`), sale enojado (`1512-1514`) y la rutina de salida trata el abandono como `abandonedOrder` si sigue en `WaitingForFood` (`2430-2456`). Queda además la señal previa de `DishAccepted` (`2343`) y el plato ya colocado en mesa.

#### Por qué no es solo teórico

- La ventana existe porque la confirmación externa muta estado y la corrutina depende de un `yield` para completar el registro (`2371-2383` vs `1388-1425`).
- La entrega externa también muta estado durante la misma fase (`2296-2342`).
- No hay guardas que impidan la entrega en esa ventana ni que eviten el “reset” posterior de la corrutina.

---

### H2 — Comensales de grupo (party) en espera de comida no se persisten ni se restauran al cargar partida

**Severidad:** Media/Alta (pérdida de comensales de grupo al continuar partida; potencial desincronización de mesa/flujo de grupo).  
**Tipo:** fuga por no persistencia/restauración.

#### Líneas que lo demuestran

- Definición de pertenencia a grupo:
  - `CustomerController.isParty` = `isPartyMember || partyController != null` (`100`).
- Captura de espera para guardado excluye explícitamente grupos:
  - `CaptureWaitingDiner()` retorna `null` si `isParty` o no está en `WaitingForFood` válido para persistir (`1428-1443`, condición en `1431`).
- `CustomerManager` solo guarda lo que `CaptureWaitingDiner()` devuelve:
  - `PopulateWaitingDiners` itera `activeCustomers` y agrega solo entradas no nulas (`128-138`).
- Restauración solo recrea entradas guardadas como clientes individuales (sin party/controller):
  - `RestoreDinersAtTables` carga `waitingDiners` y para cada entrada instancia `InstantiateCustomer(type, friend, false, resuming: true)` (`163-186`) y luego `ResumeWaiting(...)` (`185`).
  - No hay reconstrucción de `CustomerPartyController`, `PartySessionId`, `members`, `targetTable` grupal ni re-vinculación de asientos grupales.
- El guardado de mesas no serializa pedidos pendientes de comensales:
  - `Table.PopulateServingSaveEntry` guarda solo `tableInstanceID/grid/isDirty/slots` (`1674-1714`).
  - No se serializan `pendingDinerOrders`, `currentParty`, `currentCustomer`, `tableState` ni reservas de silla.
- Las sillas se ocupan en memoria pero no hay persistencia de ocupación en este flujo:
  - Reserva de grupo ocupa sillas (`Table.ReserveForParty` `812-820`).
  - Restauración individual recoloca silla ocupada para el comensal restaurado (`CustomerController.ResumeWaiting` `1448-1451`).

#### Recorrido paso a paso (estado)

1. Grupo creado: `CustomerPartyController.Setup` marca miembros `isPartyMember=true` y asigna `partyController` (`85-111`).
2. Cada miembro llega a silla y entra al flujo normal de pedido/espera (`PartySeatRoutine` → `OrderAndEatRoutine`, `1236-1273`, `1275-1426`).
3. Miembro pasa a **`WaitingForFood`** (`1404-1425`) y queda esperando entrega.
4. Al guardar, `CustomerManager.PopulateWaitingDiners` llama `CaptureWaitingDiner` (`128-138`), pero éste devuelve `null` por `isParty` (`1431`) → no se escribe entrada en `waitingDiners`.
5. Al cargar, `RestoreDinersAtTables` solo recrea entradas existentes de `waitingDiners` (`163-197`) → el miembro de grupo no se reconstruye.
6. Resultado demostrable: el comensal de grupo en espera desaparece tras cargar. Además no existe ruta de restauración de la coordinación de grupo (controller/miembros/sesión), por lo que la continuidad del grupo no se recupera desde este save.

#### Nota de alcance

- Se demuestra la **no persistencia/restauración** del comensal de grupo en espera y la ausencia de serialización de pedidos/party en mesa. No se afirma un “atasco de mesa” específico adicional sin una traza de save/load en runtime, pero sí la fuga/pérdida de esos comensales en el flujo de carga.

---

## Descartado (pedido por el usuario o revisado y sin evidencia de bug)

### D1 — Clientes generados cuando el restaurante está cerrado
**Descartado.**
- El loop de spawn solo admite cuando el restaurante está abierto y con capacidad/mesas disponibles: `CustomerManager.SpawnLoop` calcula espera y luego evalúa `isOpen = RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen` (`313-324`) y solo spawnea si `isOpen && ActiveCustomerCount < maxSimultaneousCustomers && HasAvailableTables()` (`324-347`).
- Si no existe `RestaurantOperatingManager`, el código deja `isOpen` en falso y solo loguea warning (`314-317`), por lo que no genera.
- API públicas de spawn también pasan por guardas: `CreateSingleCustomerInstance` exige `CanAdmitCustomers(1)` (`437-451`); `CanAdmitCustomers` bloquea si está admitiendo, si ROM es null/cerrado o sin capacidad/mesa (`454-459`); `TrySpawnCustomerParty` usa la misma guarda (`529-538`).
- `RestoreWaitingDiners` restaura comensales guardados (no genera nuevos) y se ejecuta en `Start` como restauración de estado (`114-116`, `141-197`).

### D2 — Grupos que se sientan en mesas con menos sillas que miembros
**Descartado (guardado por capacidad y reserva).**
- Selección de mesa: `FindBestTableForParty` solo acepta mesas `CanAccommodateParty(partySize)` (`191-212`).
- `Table.CanAccommodateParty` exige no reservada/no sucia/disponible, `partySize <= Capacity` y suficientes sillas libres contadas (`792-801`).
- `ReserveForParty` vuelve a validar, reserva mesa y marca ocupadas las sillas asignadas hasta `partySize` (`804-820`).
- `PartyLifecycleRoutine` aborta si no hay mesa (`144-157`) o si las sillas reservadas son menos que miembros (`164-168`) y llama a `CancelPartyReservation` + `DisbandPartyAndLeave`.
- `AssignPartySeat` solo asigna una silla concreta por miembro; la llegada fallida de un miembro dispara disolución del grupo (`1245-1255`).

### D3 — Comensales que pagan dos veces por un mismo plato
**No demostrado.**
- El pago está dentro de `WaitEatPayAndLeave` y protegido por `TryBeginPayment()` (`1593-1596`, `1856-1861` con `paymentCommitted`).
- La entrega válida solo ocurre una vez en estado `WaitingForFood` y cambia a `Eating` (`2298-2342`), evitando doble aceptación por el mismo cliente.
- `WaitEatPayAndLeave` se inicia una sola vez por flujo activo: `OrderAndEatRoutine` (`1425`) o `ResumeWaiting` (`1474`); `ResumeWaiting` solo se usa para entradas restauradas (`CustomerManager.RestoreDinersAtTables` llama `ResumeWaiting` en 185).
- Los eventos de pago/cierre (`TriggerCustomerServed`) están en timeout (`1511`) o en pago exitoso (`1779`) dentro de la misma corrutina.

### D4 — Propinas con paciencia en cero
**Descartado.**
- Si la paciencia llega a 0 en espera, `AdvancePatience` marca timeout y retorna `true` (`1838-1854`), y `WaitEatPayAndLeave` sale por la rama de timeout antes de pagar (`1483-1515`).
- La rama de pago (incluida propina manual) está después del loop de espera, solo al pasar a `Eating/Paying` (`1557-1596+`), por lo que no se ejecuta en el timeout por paciencia agotada.
- La propina normal depende de `satisfactionRatio > 0.6f` (`1599-1604`); bonus de música también exige satisfacción alta (`1673-1675`). La propina manual (`1612-1621`) no tiene umbral de satisfacción, pero tampoco es alcanzable con paciencia cero por la salida temprana anterior.

### D5 — Mesa reservada por un grupo que se cancela sin liberar sillas
**Descartado.**
- `Table.CancelPartyReservation` elimina pedidos de miembros del grupo, limpia `currentParty/isReserved/isOrderTakingReserved`, libera **todas** las sillas (`SetOccupied(false)`) y recalcula estado (`823-844`).
- `CustomerPartyController.DisbandPartyAndLeave` cancela la reserva de mesa (y marca sucia solo si ya había platos servidos) (`296-305`), limpia estado del grupo y ordena salida de miembros (`306-315`).
- Los fallos de asignación de grupo pasan por cancelación/disolución: mesa insuficiente o no encontrada (`152-168`) y fallo de ruta al asiento (`1251-1255`).
- En salida normal de miembro de grupo, `LeaveRestaurantRoutine` libera su silla y notifica al grupo; cuando todos terminan, `NotifyMemberFinishedEating` libera sillas y cancela reserva (`2465-2509`, `261-276`).

---

## Hipótesis observadas (no concluyentes)

- **H1 secundaria (impacto de producto):** cuando la receta deja de ser ordenable por estación vendida, el flujo actual no revalida el pedido en espera; el cliente solo sale por paciencia. Esto es consistente con la ausencia de revalidación en `WaitEatPayAndLeave` (`1477-1555`) y la dependencia de `RecipeManager.IsRecipeOrderable/HasAvailableStationFor` (`RecipeManager.cs:319-356`), pero no lo clasifiqué como “atasco infinito”, sino como espera hasta timeout.
- **Persistencia parcial de grupos:** hay evidencia de que no se restauran miembros de grupo en espera (`H2`); no observé una ruta de serialización equivalente para parties completas.

## Archivos auditados (referencia)

- `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs`
- `Assets/_Projet/Scripts/Restaurant/Table.cs`
- `Assets/_Projet/Scripts/Restaurant/Chair.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs` (solo para confirmar `IsRecipeOrderable/HasAvailableStationFor`)
