# REV_SILLAS_CLIENTES — Revisión lógica comensales sentados

**Fecha:** 2026-12-19  
**Alcance (solo lectura):** `Assets/_Projet/Scripts/Restaurant/Chair.cs`, `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Characters/CharacterExtendedAnimationPlayer.cs` (+ referencias cruzadas de `GridObject.cs`, `WorkerController.cs`, `DiningLayoutPlan.cs`).

---

## Resumen ejecutivo

| Pregunta | Resultado | Evidencia principal |
|---|---|---|
| 1) ¿Cliente al sur mira hacia la mesa (de espaldas a cámara)? | **Sí, por lógica de código.** | `Chair.cs:69-91`, `CharacterExtendedAnimationPlayer.cs:79-89`, `CustomerController.cs:2513-2525` |
| 2) ¿Cliente al norte mira de frente? | **Sí, por lógica de código.** | `Chair.cs:69-91`, `CharacterExtendedAnimationPlayer.cs:79-89` |
| 3) ¿Laterales de perfil hacia la mesa? | **Sí, por lógica de código.** | `Chair.cs:69-91`, `CharacterExtendedAnimationPlayer.cs:79-89` |
| 4) ¿Plato aparece sobre la mesa frente al cliente correcto? | **Sí, en el flujo normal; con un riesgo menor de fallback.** | `Table.cs:458-482`, `Table.cs:999-1038`, `Table.cs:398-431` |
| 5) ¿Al pagar y salir se liberan silla/mesa/plato sin reservas huérfanas? | **Parcial: hay bugs de limpieza de estado.** | `Table.cs:780-842`, `Table.cs:1474-1546`, `CustomerController.cs:2407-2496`, `WorkerController.cs:201-219` |

---

## 1) Cliente sentado al sur de la mesa: ¿mira hacia la mesa (de espaldas a la cámara)?

**Respuesta: SÍ (correcto en código).**

- `Chair.UpdateChairFacing` calcula el delta mesa-silla usando posiciones de grilla: `diffY = tableCenterY - gridPosition.y` (`Chair.cs:73-78`).
- Si la mesa está arriba de la silla (`diffY > 0`, silla al **sur** de la mesa), asigna `targetRotation = 180` (`Chair.cs:80-83`) y aplica visuals (`Chair.cs:89-90`).
- El comentario del propio método confirma la convención: sur/mesa arriba => `180° / espalda` (`Chair.cs:63-68`).
- Al sentarse, `CustomerController` deriva la dirección desde la rotación de la silla: `seatedDirection = CharacterExtendedAnimationPlayer.DirectionFromChairRotation(assignedChair != null ? assignedChair.rotationDegrees : 0)` (`CustomerController.cs:2513-2517`).
- `DirectionFromChairRotation` mapea `180 -> Up` (`CharacterExtendedAnimationPlayer.cs:79-89`).
- Luego reproduce el último frame de `Sit` en esa dirección (`CustomerController.cs:2518-2525`, `CharacterExtendedAnimationPlayer.cs:61-78`). El frame `Up` es “mirando hacia arriba/norte”, es decir hacia la mesa desde el lado sur, lo que se ve como **de espaldas a la cámara**.

**Bug:** no se detecta bug de mapeo en esta pregunta.

**Cambio propuesto:** ninguno.

---

## 2) Cliente al norte: ¿mira de frente?

**Respuesta: SÍ (correcto en código).**

- Si la silla está al norte de la mesa (mesa abajo de la silla, `diffY <= 0` en la rama vertical), `Chair.UpdateChairFacing` asigna `targetRotation = 0` (`Chair.cs:80-83`), documentado como `0° / frente` (`Chair.cs:65-66`).
- `DirectionFromChairRotation(0)` devuelve `Down` (`CharacterExtendedAnimationPlayer.cs:87-88`).
- `Down` corresponde a mirar hacia abajo/sur, o sea hacia la mesa desde el lado norte: **de frente a la cámara**.

**Bug:** no se detecta bug de mapeo en esta pregunta.

**Cambio propuesto:** ninguno.

---

## 3) Laterales: ¿de perfil hacia la mesa?

**Respuesta: SÍ (correcto en código).**

- Rama horizontal de `UpdateChairFacing`: mesa a la derecha de la silla (`diffX > 0`) => `90`; mesa a la izquierda (`diffX < 0`) => `270` (`Chair.cs:84-87`).
- `DirectionFromChairRotation`: `90 -> Right`, `270 -> Left` (`CharacterExtendedAnimationPlayer.cs:84-86`).
- Esto hace que la silla oeste mire a la derecha (hacia la mesa) y la silla este mire a la izquierda (hacia la mesa), ambos en perfil.

**Bug:** no se detecta bug de mapeo en esta pregunta.

**Cambio propuesto:** ninguno.

**Nota de consistencia (no bug funcional confirmado):** `Chair.UpdateChairFacing` usa posiciones de grilla (`gridPosition`/tamaño) (`Chair.cs:73-78`), mientras que `Table.RebindChairsToSlots` y `UpdateSeatedSortingOrder` usan posiciones mundo (`Table.cs:401-419`, `CustomerController.cs:2583-2599`). Es coherente en layouts ortogonales normales, pero conviene no mezclar convenciones si se agregan offsets no uniformes.

---

## 4) ¿El plato aparece sobre la mesa frente al cliente correcto?

**Respuesta: SÍ en el flujo normal.** El slot se resuelve por la silla asignada al cliente y los slots se enlazan por posición de silla.

### Flujo observado
- Al colocar plato, `Table.PlaceDish` resuelve el cliente objetivo (`targetCustomer` o `matchingOrder.customer`) y llama `FindSlotForCustomer(customerForPlacement)` (`Table.cs:999-1011`).
- `FindSlotForCustomer` prioriza el slot cuyo `boundChair == customer.assignedChair` y no esté tomado (`Table.cs:458-462`). Si no, usa el slot libre más cercano a la posición del cliente (`Table.cs:464-476`) y solo luego cualquier slot libre no-centro (`Table.cs:480-481`).
- `RebindChairsToSlots` asigna slots por posición relativa silla-mesa: sur -> prefijo `S` (slots del lado sur), norte -> `N`, oeste -> `West`, este -> `East` (`Table.cs:398-431`). Los slots sur tienen `heightH - dy` y norte `heightH + dy` (`Table.cs:266-274`), o sea quedan del lado correspondiente de la mesa.
- `PlaceDishOnSlotInternal` coloca el dish en el anchor/localOffset del slot y registra `slot.placedDish` (`Table.cs:1059-1129`).
- `GetDishForCustomer` recupera por `personalDish`, luego por `boundChair == assignedChair`, luego por orden entregada (`Table.cs:1439-1465`).

### Riesgo/bug menor (no rompe el caso normal)
**B4.1 — Fallback puede elegir slot de otro comensal si el binding silla-slot falta.**  
Si por cualquier desincronización `assignedChair` no está enlazada a un slot, `FindSlotForCustomer` cae a “slot libre más cercano al cliente” (`Table.cs:464-476`). En mesas llenas o con offsets, podría no ser el slot “frontal” esperado.

**Cambio exacto propuesto (mínimo, defensivo):** en `Table.FindSlotForCustomer`, antes del fallback por distancia, intentar resolver por lado de la silla respecto a la mesa cuando hay `assignedChair` pero no hay binding de slot:

```csharp
// Table.cs, dentro de FindSlotForCustomer(CustomerController customer), tras el bloque lines 458-462
if (customer != null && customer.assignedChair != null)
{
    Vector3 diff = customer.assignedChair.transform.position - transform.position;
    TableSurfaceSlot sideSlot = null;
    if (diff.y < -0.3f && Mathf.Abs(diff.x) < Mathf.Max(0.8f, CurrentSizeX * 0.5f))
        sideSlot = FindClosestFreeSlotWithPrefix(customer.assignedChair.transform.position, "S");
    else if (diff.y > 0.3f && Mathf.Abs(diff.x) < Mathf.Max(0.8f, CurrentSizeX * 0.5f))
        sideSlot = FindClosestFreeSlotWithPrefix(customer.assignedChair.transform.position, "N");
    else if (diff.x < -0.3f)
        sideSlot = surfaceSlots.Find(s => s.slotId == "West" && !IsSlotTaken(s));
    else if (diff.x > 0.3f)
        sideSlot = surfaceSlots.Find(s => s.slotId == "East" && !IsSlotTaken(s));

    if (sideSlot != null) return sideSlot;
}
```

Esto mantiene prioridad por silla asignada y evita caer al “más cercano” cuando solo falta el binding.

---

## 5) Al pagar y salir: ¿se liberan silla, mesa y plato (sin reservas huérfanas)?

**Respuesta: PARCIAL.** La liberación básica ocurre, pero hay estados huérfanos en rutas de cancelación/suciedad.

## 5.A Lo que sí se libera correctamente

- **Silla al salir (referencia runtime):** `ReleaseTableReference()` hace `assignedChair.SetOccupied(false)` y limpia refs (`CustomerController.cs:1050-1065`), y se llama al final de `LeaveRestaurantRoutine` (`CustomerController.cs:2484`).
- **Silla en timeout/abandono (mesa):** `CancelCustomerReservation` libera todas las sillas (`chair.SetOccupied(false)`) y deja la mesa disponible si no está sucia/limpiando (`Table.cs:814-842`).
- **Plato al comer/pagar:** en pago se marca slot comido y se nulifica `personalDish` (`CustomerController.cs:1721-1725`); `MarkSlotEaten` destruye el dish, libera socket y pasa slot a `EmptyDirty` (`Table.cs:1372-1425`).
- **Plato al salir sin comer:** si no comió y la mesa no está sucia, destruye `personalDish` (`CustomerController.cs:2444-2456`).
- **Limpieza final:** `FinishCleaning` limpia platos/slots/serving visuals y resetea flags/reservas principales (`Table.cs:1526-1546`, `Table.cs:1548-1607`).

## 5.B Bugs / huérfanos detectados

### B5.1 — `isOrderTakingReserved` no se limpia en cancelaciones/dirty de mesa (reserva huérfana)
**Evidencia:**  
- `CancelCustomerReservation` limpia `isCleaningReserved` pero **no** `isOrderTakingReserved` (`Table.cs:828-836`).  
- `CancelPartyReservation` no limpia `isOrderTakingReserved` ni `isCleaningReserved` (`Table.cs:780-801`).  
- `MarkDirty` limpia `isCleaningReserved` pero **no** `isOrderTakingReserved` (`Table.cs:1474-1479`).  
- `FinishCleaning` sí lo limpia (`Table.cs:1539`).  
- Worker sí sabe limpiar ambos en `ReleaseReservations()` (`WorkerController.cs:201-219`).

**Impacto:** una mesa puede quedar con `isOrderTakingReserved=true` bloqueando toma de comanda por worker (`WorkerController` filtra por `!table.isOrderTakingReserved`, p. ej. `WorkerController.cs:1356`, `1373`) aunque ya no haya cliente válido.

**Cambio exacto propuesto:**

```csharp
// Table.cs CancelCustomerReservation(), junto a isCleaningReserved
isCleaningReserved = false;
isOrderTakingReserved = false; // FIX: evitar reserva huérfana de toma de comanda
```

```csharp
// Table.cs CancelPartyReservation(), al cancelar reserva de grupo
isReserved = false;
isCleaningReserved = false;      // FIX
isOrderTakingReserved = false;   // FIX
foreach (var chair in chairs)
{
    if (chair != null) chair.SetOccupied(false);
}
```

```csharp
// Table.cs MarkDirty(), junto a isCleaningReserved
needsCleaning = true;
isCleaningReserved = false;
isOrderTakingReserved = false; // FIX: mesa sucia no debe conservar reserva de toma de orden
currentCustomer = null;
```

### B5.2 — `MarkDirty()` no limpia estado de pedido/grupo; queda data stale en mesa sucia
**Evidencia:** `MarkDirty()` pone `Dirty/needsCleaning`, libera sillas y limpia `currentCustomer`, pero no limpia `pendingDinerOrders`, `currentOrder`, `tableCoordinatedDish`, `currentParty`, `isReserved` (`Table.cs:1474-1518`). `FinishCleaning()` sí limpia estos campos (`Table.cs:1535-1543`).

**Impacto:** no bloquea reasignación porque la mesa queda `Dirty` (`HasAvailableChair` rechaza por `needsCleaning/tableState`, `Table.cs:719-731`), pero deja estado huérfano/stale (afecta auditoría, guards como `BlocksBuilding`, depuración y posibles transiciones futuras).

**Cambio exacto propuesto:**

```csharp
// Table.cs MarkDirty(), antes de liberar sillas (o antes de persistir)
pendingDinerOrders.Clear();
currentOrder = null;
tableCoordinatedDish = null;
currentParty = null;
isReserved = false;
isOrderTakingReserved = false; // ver B5.1
```

*(Mantener `needsCleaning/tableState=Dirty` y la liberación de sillas tal como está.)*

### B5.3 — `CancelCustomerReservation` limpia solo cuando `currentCustomer == customer` o null
**Evidencia:** la limpieza fuerte (sillas/liberar estado/Available) está dentro de `if (currentCustomer == null || currentCustomer == customer)` (`Table.cs:827-841`). Antes solo remueve el pedido (`RemoveDinerOrder`, `Table.cs:816`).

**Impacto:** si se llama con un customer que no es `currentCustomer` (referencia desincronizada), se elimina su orden pero puede no liberarse silla/estado reservado completo. Caso borde, pero genera huérfano potencial.

**Cambio exacto propuesto:**

```csharp
// Table.cs CancelCustomerReservation(CustomerController customer)
RemoveDinerOrder(customer);
if (tableState == TableState.Dirty || tableState == TableState.Cleaning || needsCleaning)
{
    if (currentCustomer == customer) currentCustomer = null;
    if (currentParty != null && currentParty.members != null && !currentParty.members.Contains(customer))
        return;
}

// Si la mesa no tiene ya dueño válido, o el dueño es este customer, liberar totalmente.
bool ownsTable = currentCustomer == customer;
bool tableHasNoOwner = currentCustomer == null;
bool noPendingOrders = pendingDinerOrders == null || pendingDinerOrders.Count == 0;
if (ownsTable || (tableHasNoOwner && noPendingOrders))
{
    currentCustomer = null;
    isReserved = false;
    isOrderTakingReserved = false; // FIX B5.1
    tableState = TableState.Available;
    currentOrder = null;
    tableCoordinatedDish = null;
    needsCleaning = false;
    isCleaningReserved = false;
    foreach (var chair in chairs) { if (chair != null) chair.SetOccupied(false); }
}
```

### B5.4 — Salida de party: depende del `CustomerPartyController` para marcar dirty
**Evidencia:** en `LeaveRestaurantRoutine`, ruta party/no-solo solo quita orden, libera su silla y notifica al party; no marca mesa dirty ni disponible (`CustomerController.cs:2460-2472`). El comentario indica que el party controller gestiona el dirty.

**Impacto:** no es bug por sí solo dentro de estos archivos, pero es punto de riesgo de huérfano si el party controller no completa la transición (p. ej. desbande incompleto). Recomiendo validar `CustomerPartyController` en revisión separada.

**Cambio propuesto (defensivo, opcional):** al notificar el último miembro servido, asegurar en party controller que si no quedan miembros activos/pedidos pendientes se ejecute `assignedTable.MarkDirty()` o `CancelCustomerReservation` según `hadEaten`.

---

## Hallazgos adicionales (contexto)

- **Posición sentada:** el cliente se coloca en `assignedChair.GetSitPosition()` (`CustomerController.cs:1224`, `1259`). `GetSitPosition()` usa `sitPosition` o la posición del chair (`Chair.cs:52-55`); la silla ya incorpora `SeatOffset()` al posicionarse en mundo (`GridObject.cs:148`, `Chair.cs:95-103`), por lo que la posición base es consistente.
- **Sorting sentado:** `UpdateSeatedSortingOrder()` pone al cliente detrás de la mesa en silla norte (`tableOrder - 1`) y delante en silla sur (`tableOrder + 4`) (`CustomerController.cs:2583-2599`), coherente con la vista top-down.
- **Entrega de plato y ocupación de slot:** `IsSlotTaken` considera tanto `slot.IsOccupied` como ocupación real del `FurnitureSocketHost` (`Table.cs:489-496`), evitando solapar plato con props en el mismo socket.
- **Persistencia dirty/serving:** `MarkDirty` convierte platos servidos a `EmptyDirty` y `FinishCleaning` limpia todos los slots/platos (`Table.cs:1480-1495`, `1526-1607`), lo cual cuadra con el flujo visual Sims.

---

## Conclusión por pregunta (directa)

1. **Sí.** Silla al sur (rotación 180) => dirección `Up` => mira a la mesa y queda de espaldas a cámara (`Chair.cs:80-83`, `CharacterExtendedAnimationPlayer.cs:85`, `CustomerController.cs:2513-2525`).
2. **Sí.** Silla al norte (rotación 0) => dirección `Down` => mira a la mesa y queda de frente (`Chair.cs:80-83`, `CharacterExtendedAnimationPlayer.cs:87-88`).
3. **Sí.** Oeste mira `Right` (90) y este mira `Left` (270), perfiles hacia la mesa (`Chair.cs:84-87`, `CharacterExtendedAnimationPlayer.cs:84-86`).
4. **Sí, normalmente.** El plato se asigna al slot enlazado a la silla del cliente (`Table.cs:458-462`, `999-1038`, `398-431`). Riesgo menor: fallback por cercanía si falta binding (propuesta B4.1).
5. **Parcial.** Silla/plato se liberan en los flujos principales, pero hay huérfanos de estado: `isOrderTakingReserved` no se limpia en cancel/dirty (`Table.cs:780-842`, `1474-1546`) y `MarkDirty` deja pedidos/orden/grupo stale (`Table.cs:1474-1518`). FinishCleaning sí sanea (`Table.cs:1526-1546`).

**No se ejecutó Unity ni se modificó código/escenas; solo se generó este informe.**
