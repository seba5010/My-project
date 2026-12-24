# REV_CLIENTES_CICLO — Revisión de arreglos del ciclo de vida de clientes

**Repositorio:** Villa del Chef  
**Ámbito:** Auditoría de solo lectura (no se modificó código fuente)  
**Archivos canónicos revisados:**
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/Restaurant/Table.cs`
- `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` (contexto de llamadas)
- `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs` (contexto de llamadas)
- `QA_CLIENTES_CICLO.md` (referencia de los arreglos documentados)

---

## 1. Resumen ejecutivo

Se verificó que los 3 arreglos documentados en `QA_CLIENTES_CICLO.md` coinciden con el código real de los archivos canónicos. Los 3 arreglos están **correctamente aplicados**. No se detectaron regresiones derivadas de dichos arreglos.

**Veredicto final:** APROBADO — sin regresiones, sin acciones de código pendientes.

---

## 2. Hallazgos por arreglo

### Arreglo 1 — Cliente sin silla no reserva mesa (CustomerLifecycleRoutine)

- **Archivo:línea:** `Assets/_Projet/Scripts/Customers/CustomerController.cs:1483` (método), comprobación en `:1497-1502`
- **Gravedad del defecto corregido:** Alta — una mesa podía marcarse como reservada (`ReserveForCustomer`) aunque no hubiera silla disponible, dejando la mesa "huérfana" (ocupada para siempre) y al cliente sin asiento.
- **Estado:** **CORRECTAMENTE APLICADO**
- **Código actual (líneas 1497-1505):**
  ```csharp
  assignedChair = foundTable.GetFirstAvailableChair();            // 1497
  if (assignedChair == null)
  {
      yield return LeaveRestaurantRoutine();                      // 1500
      yield break;                                                // 1501
  }
  assignedTable = foundTable;                                     // 1503
  assignedChair.SetOccupied(true);                                // 1504
  assignedTable.ReserveForCustomer(this);                         // 1505
  ```
- **Análisis:** La validación `assignedChair == null` ocurre **antes** de `ReserveForCustomer` (1505). Si no hay silla, el cliente se va mediante `LeaveRestaurantRoutine()` y nunca se reserva la mesa. El orden es correcto: primero se confirma la silla, luego se asignan mesa y reserva.
- **Corrección sugerida:** Ninguna adicional; el arreglo ya está aplicado correctamente.

### Arreglo 2 — Guardia nula en PartySeatRoutine

- **Archivo:línea:** `Assets/_Projet/Scripts/Customers/CustomerController.cs:1587` (método), guardia en `:1589`
- **Gravedad del defecto corregido:** Media-Alta — un miembro de grupo con `chair == null` (o mesa nula) caminaba hacia una silla inexistente, quedando bloqueado o desincronizado.
- **Estado:** **CORRECTAMENTE APLICADO**
- **Código actual (línea 1589):**
  ```csharp
  if (chair == null || assignedTable == null)
  ```
- **Análisis:** La condición usa operador `||` (ambos casos nulos cubiertos) y dispara `DisbandPartyAndLeave()` / `LeaveRestaurantRoutine()`, por lo que el miembro abandona en lugar de caminar a una silla nula. El parámetro `chair` y el campo `assignedChair` se asignan juntos en `AssignPartySeat` (líneas ~1581-1585), por lo que no hay inconsistencia entre el valor comprobado y el usado después.
- **Corrección sugerida:** Ninguna adicional.

### Arreglo 3 — CancelCustomerReservation no libera mesa de grupo (Table.cs)

- **Archivo:línea:** `Assets/_Projet/Scripts/Restaurant/Table.cs:1113` (método), guardia en `:1117`
- **Gravedad del defecto corregido:** Alta — al cancelar la reserva de un cliente individual sobre una mesa con grupo activo (`currentParty != null`), el código antiguo podía limpiar `currentCustomer`, `isReserved`, `tableState` y las sillas, liberando prematuramente la reserva de un grupo.
- **Estado:** **CORRECTAMENTE APLICADO**
- **Código actual (líneas 1115-1117):**
  ```csharp
  RemoveDinerOrder(customer);                          // 1115 (siempre se ejecuta)
  if (currentCustomer != null && currentCustomer != customer) return;  // 1116
  if (currentParty != null) return;                    // 1117 — guardia nueva
  ```
- **Análisis:** Cuando `currentParty != null`, el método retorna antes de tocar `isReserved`, `tableState`, `currentCustomer` ni las sillas, preservando la reserva del grupo. La liberación de grupos le corresponde exclusivamente a `CancelPartyReservation`, invocada desde `CustomerPartyController.ReleaseReservation()` (línea 301), `CustomerPartyController.PartyLifecycleRoutine()` (línea 200), `CustomerManager` (línea 360) y `ServiceRecoveryPresenter` (línea 664).
- **Corrección sugerida:** Ninguna adicional.

---

## 3. Verificación de regresiones

### Regresión 1 — ¿Mesa de grupo ocupada para siempre por el `return` temprano?

**Resultado: NO es regresión.**

El `return` de la línea 1117 solo se alcanza cuando `currentParty != null`. Todas las llamadas productivas a `CancelCustomerReservation` ocurren en contexto de cliente individual (solo), donde `currentParty == null`:

| Llamada | Archivo:línea | Contexto | currentParty |
|---|---|---|---|
| `OnReturnToPool` | CustomerController.cs:1297 | `!isPartyMember` (solo) | null |
| pathfinding fallido | CustomerController.cs:1537 | cliente individual | null |
| salida sin comer | CustomerController.cs:2947 | rama `else` (no party) | null |
| servicio de recuperación | ServiceRecoveryPresenter.cs:573 | `isPartyGroup == false` | null |
| servicio de recuperación | ServiceRecoveryPresenter.cs:610 | `isPartyGroup == false` | null |
| último miembro sin grupo | ServiceRecoveryPresenter.cs:668 | solo cuando `table.currentParty == null` (líneas 662-668) | null |

La liberación de mesas de grupo usa `CancelPartyReservation` vía `CustomerPartyController.ReleaseReservation()` (Table.cs no está involucrado), por lo que el guardia no bloquea ninguna liberación legítima. No hay mesa dejada huérfana.

### Regresión 2 — ¿Cliente sin silla descuenta reputación o cuenta como perdido en misiones?

**Resultado: NO es regresión para el caso "sin silla".**

- La penalización de reputación (`EconomyManager.Instance.ModifyReputation(-repPenalty)`, `WaitEatPayAndLeave` ~línea 1861) y `GameEvents.TriggerCustomerServed(this, false)` (~línea 1873) solo se aplican dentro de `WaitEatPayAndLeave`, es decir, cuando el cliente **ya se sentó y esperó comida hasta agotar la paciencia** (`currentState == WaitingForFood`). Ese es un caso distinto al de "sin silla".
- Un cliente que se va sin silla abandona durante `FindingTable`/`WalkingToTable` (líneas 1497-1502 o 1589-1594), nunca alcanza `WaitingForFood`, por lo que `abandonedOrder` (línea 2878) es `false` y no se ejecuta `CompleteByOrderId(..., false)` ni diálogo de `LeavingAngry` por abandono de pedido.
- El progreso de misiones `QuestType.ServeCustomers` solo se incrementa en la ruta de éxito (`CustomerController.cs:2158`), nunca al irse sin ser atendido. `TriggerCustomerLeft` (línea 2969) solo notifica la salida; no cuenta como cliente perdido ni falla la misión.

### Regresión 3 — ¿Cliente se va sin silla en lugar de esperar cuando la mesa se libera en segundos?

**Resultado: NO es regresión; es el comportamiento documentado como corregido.**

El código actual (líneas 1497-1502 y 1589-1594) hace que el cliente se vaya inmediatamente cuando no hay silla disponible, sin espera ni reintento. No hay evidencia en el código de que deba esperar a que se libere una silla; ese comportamiento de "irse inmediatamente" es precisamente el que `QA_CLIENTES_CICLO.md` documenta como arreglo aplicado. Si se requiriera espera/reintento, sería un requisito de diseño nuevo, no una regresión de los arreglos revisados.

---

## 4. Falsos positivos descartados

1. **Reputación / línea 1861:** Se revisó como posible regresión del caso "sin silla". La penalización `ModifyReputation(-repPenalty)` vive en `WaitEatPayAndLeave` y solo se dispara si `currentState == WaitingForFood` y se agota la paciencia esperando comida. Un cliente que nunca consiguió silla nunca llega a ese estado, así que no aplica. Descártase como falso positivo.
2. **Mesa ocupada para siempre (`CancelCustomerReservation`):** El `return` temprano por `currentParty != null` se interpretó inicialmente como riesgo de bloquear mesas de grupo. Se verificó que las mesas de grupo se liberan exclusivamente por `CancelPartyReservation` (`ReleaseReservation`, línea 301) y que `CancelCustomerReservation` nunca se invoca con `currentParty != null` en flujo productivo. Descártase como falso positivo.
3. **Cliente perdido en misiones:** `TriggerCustomerLeft` no decrementa ni falla ninguna misión; el progreso `ServeCustomers` solo suma en éxito. Descártase como falso positivo.

---

## 5. Conclusión

Los 3 arreglos documentados en `QA_CLIENTES_CICLO.md` están correctamente aplicados en los archivos canónicos (`CustomerController.cs` y `Table.cs`), en las líneas exactas indicadas. No se encontraron regresiones derivadas de dichos arreglos, y los posibles falsos positivos (reputación, mesa de grupo bloqueada, cliente perdido en misiones) fueron verificados y descartados.

**Veredicto:** APROBADO — sin regresiones, sin acciones de código pendientes.
