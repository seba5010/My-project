# QA_GRUPOS_CLIENTES

**Fecha:** 2026-12-23
**Alcance:** ciclo de grupos de comensales (`CustomerPartyController`, `CustomerManager`, `CustomerController`).
**Restricciones respetadas:** no se ejecutó Unity; no se usó git para escribir (ni commit/push/reset/checkout/clean/stash/add); no se borraron archivos; no se tocaron arte, escenas, `SaveData`, `QuestSO`, ni fórmulas de precios/tiempos.
**Archivos editables de esta tarea:** `Assets/_Projet/Scripts/Customers/` y `Assets/_Projet/Scripts/Core/Editor/QaGruposClientesEditModeTests.cs`.

> Nota de concurrencia: otros agentes editan en paralelo. En `CustomerController.cs` cambiaron líneas fuera de este alcance durante la revisión, por lo que el informe cita **métodos**, no números de línea.

---

## 1. Archivos revisados

| Archivo | Rol |
| :--- | :--- |
| `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` | Ciclo de vida del grupo, reserva, disolución, pago consolidado de miembros |
| `Assets/_Projet/Scripts/Customers/CustomerController.cs` | Asiento de grupo, espera/paciencia, cobro por integrante, salida, retorno al pool |
| `Assets/_Projet/Scripts/Managers/CustomerManager.cs` | Admisión de grupos, tope por nivel, tamaño de grupo (solo lectura: no editable en esta tarea) |
| `Assets/_Projet/Scripts/Restaurant/Table.cs` | Contrato de reserva/liberación usado por el grupo (solo lectura: prohibido editar) |
| `Assets/_Projet/Scripts/Restaurant/Chair.cs` | Ocupación de sillas (solo lectura) |
| `Assets/_Projet/Scripts/Narrative/V8/V8ConversationCoordinator.cs` | Propietario de conversaciones V8 (solo lectura) |
| `Assets/_Projet/Scripts/Core/Editor/RevGruposEditModeTests.cs` y demás suites de grupos existentes | Cobertura ya existente (referencia) |

---

## 2. Verificación de los 6 puntos solicitados

### 2.1 Un grupo nunca se sienta en una mesa con menos sillas que integrantes → **CORRECTO**

- `CustomerPartyController.FindBestTableForParty(int)` solo acepta mesas con `Table.CanAccommodateParty(partySize)`.
- `Table.CanAccommodateParty` exige mesa no reservada/no sucia/`Available`, `partySize <= Capacity` y **cuenta las sillas realmente libres** (`availableChairs >= partySize`).
- `Table.ReserveForParty` vuelve a validar y marca ocupadas exactamente `partySize` sillas.
- `CustomerPartyController.PartyLifecycleRoutine` aborta si `assignedChairs.Count < PartySize`: cancela la reserva (`CancelPartyReservation`) y disuelve el grupo (`DisbandPartyAndLeave`). Nunca se sienta parcialmente.
- `Table.CancelPartyReservation` libera todas las sillas y limpia `currentParty/isReserved/isOrderTakingReserved`, por lo que una reserva fallida no deja basura.

**Prueba añadida:** `Grupo_ConMenosSillasQueIntegrantes_NoReservaMesa`, `BusquedaDeMesa_DescartaMesasSinSillasSuficientes`.

### 2.2 Niveles 1 y 2: máximo 2 clientes y sin grupos mayores → **CORRECTO** (`CustomerManager`, no editable)

- `CustomerManager.SpawnLimit` devuelve `Mathf.Min(2, maxSimultaneousCustomers)` cuando `ProgressionManager.CurrentLevel <= 2` (y el máximo configurado desde nivel 3).
- `CustomerManager.CanAdmitCustomers(count)` rechaza si `count > SpawnLimit - ActiveCustomerCount`; `TrySpawnCustomerParty` pasa siempre por esa guarda (también `SpawnCustomerParty`, el único spawn público de grupos).
- `SpawnLoop` elige `SelectPartySize()` (2..8) pero, si no se admite, cae a un cliente individual: en nivel 1-2 nunca se materializa un grupo de 3+.
- Sin `ProgressionManager` se asume nivel 1 (tope 2), igual que sin gestor de operación no se admite a nadie.

**Prueba añadida:** `Niveles1y2_SoloAdmitenDosClientes_YNoGruposMayores` (nivel 1: 2 sí, 3 no; nivel 2: 3 no; con 1 activo: 2 no, 1 sí; nivel 3: 3 sí).

### 2.3 Si un integrante se va por paciencia, el resto no queda sentado ni la mesa reservada → **CORRECTO**

- En `CustomerController.WaitEatPayAndLeave`, al agotarse la paciencia (`AdvancePatience` devuelve `true`): se retira su comanda de la mesa, se oculta burbuja/barra, se penaliza reputación y se emite `CustomerServed(false)`.
- Si es miembro de grupo con controlador válido, llama a `CustomerPartyController.DisbandPartyAndLeave()` (no solo a su propia salida).
- `DisbandPartyAndLeave` libera la mesa (`ReleaseReservation` → `CancelPartyReservation` + `MarkDirty` si hubo servicio), desprende a todos los miembros (`DetachDepartingMembers`) y ordena salir a cada uno (`LeaveRestaurant`, que reinicia sus corrutinas).
- `NotifyMemberFinishedEating` espera a que cada miembro original esté completado o en `Leaving`, evitando que una mesa quede reservada por un grupo a medias.
- `PartyLifecycleRoutine` también se autodisuelve si no encuentra mesa (tras un reintento) o si un miembro ya no es el original.

**Prueba añadida:** `MiembroSinPaciencia_DisuelveGrupo_YLiberaMesa` (ejecuta la corrutina real de espera con paciencia 0 y comprueba mesa/sillas liberadas y miembros desprendidos).

### 2.4 Pago y propina una sola vez por grupo/integrante → **CORRECTO**

- `CustomerController.WaitEatPayAndLeave` es el único punto que cobra y llama antes a `TryBeginPayment()`, que devuelve `false` en la segunda llamada gracias a `paymentCommitted`.
- `paymentCommitted` solo se reinicia en el ciclo de pool (`OnSpawnFromPool`/`OnReturnToPool`) y en `Setup`, nunca dentro de una misma visita.
- Una visita no puede entrar dos veces a `WaitEatPayAndLeave`: `OrderAndEatRoutine` sale con `yield break` en la rama de entrega inmediata y `ResumeWaiting` solo se usa en instancias restauradas recién creadas.
- La propina se calcula en ese mismo punto único (satisfacción, bono manual, aderezos, música, maestría y bono social de grupo) y se acredita junto al pago vía `EconomyManager.RecordServiceIncome`.

**Prueba añadida:** `Pago_SeComprometeUnaSolaVez_PorIntegrante`.

### 2.5 La mesa se libera y se puede limpiar → **CORRECTO** (con un pendiente fuera de alcance)

- `ReleaseReservation` calcula `needsCleanup` (platos servidos, slots ocupados, miembros servidos/comidos) antes de `CancelPartyReservation`; si hubo servicio deja la mesa `Dirty` con `needsCleaning = true`.
- `Table.StartCleaning` → `FinishCleaning` devuelve la mesa a `Available`, limpia platos/slots/pedidos y flags.
- Si no hubo servicio, el grupo abandona una mesa limpia y queda `Available` de inmediato.
- **Pendiente (fuera de alcance, `Table.cs`/`ServiceRecoveryPresenter.cs`):** si otro sistema cancela primero la reserva del grupo (p. ej. `ServiceRecoveryPresenter.ReleaseOnlyAffectedGroupMember` → `CancelPartyReservation`), la mesa queda `Available` con slots servidos y la liberación posterior del grupo ya no puede marcarla sucia (`targetTable.currentParty != this`). No se reproduce en el ciclo normal de grupo, donde `ReleaseReservation` siempre cancela antes de marcar.

**Prueba añadida:** `GrupoServido_AlTerminarTodos_MesaQuedaSuciaYLimpia`.

### 2.6 Sin burbujas ni referencias colgando al destruir el cliente → **1 BUG CORREGIDO**

Lo que ya estaba bien:
- `CustomerController.OnDisable` oculta burbuja y barra de paciencia y saca al cliente de la lista estática de burbujas vecinas.
- `OnReturnToPool` llama `CustomerOrderDialoguePresenter.Shared.EndOrder(...)`, libera mesa/silla (`ReleaseTableReference`), limpia pedido, plato, estado de pago y pertenencia al grupo, y avisa al grupo (`ReturnMemberToPool`).
- `CustomerPartyController.ReturnMemberToPool` anula la referencia del miembro y notifica el cierre del grupo.

Lo que faltaba (corregido):
- Las **solicitudes de conversación V8** (cola/activa) propiedad del cliente sobrevivían al retorno al pool. La instancia del pool se reutiliza con la misma referencia, así que una visita nueva podía heredar la burbuja y el "turno" de la visita anterior (`V8ConversationCoordinator.HasOwnerRequest` compara por referencia de componente).

---

## 3. Bug corregido

| # | Archivo | Método | Corrección |
| :--- | :--- | :--- | :--- |
| 1 | `Assets/_Projet/Scripts/Customers/CustomerController.cs` | `OnReturnToPool()` | Tras `EndOrder(...)` se obtiene el coordinador V8 existente (`GetExistingInstance`, sin crearlo) y se llama `CancelForOwner(this)`, cancelando su solicitud activa/en cola. |

Es una corrección mínima y simétrica a la limpieza de `CustomerOrderDialoguePresenter` que ya existía. No crea el coordinador si no existe, no toca la burbuja del grupo (su propietario es `CustomerPartyController` y la limpia `V8PartyConversationBridge.OnDestroy`).

---

## 4. Falsos positivos descartados (verificados en código, sin cambio)

| Hallazgo previo | Veredicto |
| :--- | :--- |
| "Grupo sentado en mesa con menos sillas" | **Falso positivo**: `CanAccommodateParty` cuenta sillas libres y la rutina aborta si faltan reservas. |
| "Doble pago de comensales" | **Falso positivo**: `paymentCommitted` bloquea el segundo cobro por visita; se reinicia solo al reutilizar del pool. |
| "Cancelar reserva de grupo no libera sillas" | **Falso positivo**: `CancelPartyReservation` libera todas las sillas y limpia flags. |
| `isOrderTakingReserved` huérfano en `CancelPartyReservation`/`MarkDirty` | **Falso positivo** en el código actual: ambos lo ponen en `false` (los informes antiguos estaban desactualizados). |
| "Paciencia que nunca baja" | **Falso positivo**: se descuenta en `WaitEatPayAndLeave` vía `AdvancePatience`. |

---

## 5. Pendientes documentados (fuera de los archivos editables)

1. **Persistencia de grupos:** `CustomerController.CaptureWaitingDiner` excluye a los miembros de grupo (`isParty`) y no hay restauración de `CustomerPartyController`/miembros/sesión. Un guardado a mitad de servicio pierde a los comensales de grupo en espera. Requiere `CustomerManager`/`SaveData` (no editable aquí). Ya figura en `Reports/L4_12/PENDIENTES_LANZAMIENTO.md`.
2. **Mesa liberada con platos servidos por cancelación externa:** `Table.CancelPartyReservation` desde `ServiceRecoveryPresenter` no marca sucia la mesa ni limpia los slots. Requiere tocar `ServiceRecoveryPresenter.cs`/`Table.cs` (prohibidos en esta tarea).
3. **`Table.MarkDirty` no limpia `currentParty`** (sí `currentCustomer`): si una mesa de grupo se ensucia por una vía externa antes de cancelar la reserva, la referencia queda hasta el `FinishCleaning` (que tampoco la limpia). No se encontró camino reproducible en el ciclo normal de grupo; se documenta por seguridad.
4. **Números de línea cambiantes:** por ediciones concurrentes de otros agentes, este informe referencia métodos y no líneas.

---

## 6. Pruebas añadidas

`Assets/_Projet/Scripts/Core/Editor/QaGruposClientesEditModeTests.cs` (categoría `VDC_QA_GRUPOS_CLIENTES`):

1. `Grupo_ConMenosSillasQueIntegrantes_NoReservaMesa`
2. `BusquedaDeMesa_DescartaMesasSinSillasSuficientes`
3. `Niveles1y2_SoloAdmitenDosClientes_YNoGruposMayores`
4. `MiembroSinPaciencia_DisuelveGrupo_YLiberaMesa`
5. `Pago_SeComprometeUnaSolaVez_PorIntegrante`
6. `GrupoServido_AlTerminarTodos_MesaQuedaSuciaYLimpia`
7. `DevolverAlPool_QuitaBurbujaVinculosYSolicitudV8`

Cada miembro usado fue verificado con `grep` en el código (públicos: `Table.ReserveForParty/currentParty/isReserved/tableState/needsCleaning/pendingDinerOrders/StartCleaning/FinishCleaning`, `CustomerPartyController.Setup/members/targetTable/assignedChairs/PartySize/dishesServedCount/hasFinishedEating/NotifyMemberServed/NotifyMemberFinishedEating/DisbandPartyAndLeave/FindBestTableForParty`, `CustomerController.OnSpawnFromPool/OnReturnToPool/orderBubble/partyController/assignedTable/assignedChair/currentState/currentPatience/maxPatience`, `V8ConversationCoordinator.EnsureInstance/GetExistingInstance/ClearTemporary/TryRequestSolo/IsOwnerBusy`, `V8ConversationBubbleUI.Instance`, `CustomerManager.maxSimultaneousCustomers/activeCustomers`). Los privados usados por reflexión (`CustomerManager.CanAdmitCustomers`, `ProgressionManager.currentLevel`, `RestaurantOperatingManager.isOpen`, `CustomerController.WaitEatPayAndLeave/TryBeginPayment`) se comprueban con `Assert.IsNotNull` antes de invocarse. No se usa `GetInstanceID` y todas las variables están declaradas.

> Las pruebas no se ejecutaron aquí (sin Unity en este entorno); quedan listas para que Claude las corra en batchmode.

---

## 7. Segunda pasada de verificación

Revisión independiente de los 6 puntos del encargo sobre el árbol actual: se mantienen las conclusiones de la sección 2.

- **Bug V8 al devolver el cliente al pool:** verificado en código que `CustomerController.OnReturnToPool` llama a `v8Coordinator.CancelForOwner(this)`; la corrección ya está en el árbol y no se duplicó.
- **Pruebas deterministas añadidas** a `QaGruposClientesEditModeTests.cs` (además de las 1-7):
  8. `ReservaConSillasParcialmenteOcupadas_SoloTomaLasLibres`: mesa de 4 con 1 silla ocupada por otro comensal → un trío reserva exactamente las 3 libres sin tocar la ajena; un grupo de 4 es rechazado sin mutar la mesa.
  9. `GrupoServido_DisueltoPorPaciencia_MesaQuedaSuciaYLimpia`: grupo ya servido que se disuelve → mesa `Dirty` con `needsCleaning`, sillas libres y ciclo de limpieza hasta `Available`.
  10. `DevolverAlPool_MiembroDeGrupo_RetiraPedidoYLiberaSilla`: al volver un miembro al pool se retiran su pedido y su silla y el grupo no retiene la referencia.
- **Observaciones menores documentadas, sin cambio** (no son bugs claros ni reproducibles en el ciclo normal):
  - `CustomerPartyController.PartySize` cuenta los huecos nulos de `members`: si un miembro vuelve al pool antes que el resto, `isSeated`/`dishesServedCount` pueden no cerrar. El grupo se disuelve al irse un miembro, así que no se reproduce.
  - `DisbandPartyAndLeave` no marca `hasFinishedEating = true`; los miembros que esperaban ese flag son detenidos por `LeaveRestaurant` y el grupo se destruye a los 5 s, sin espera infinita.
- **Estado de ejecución:** NOT_RUN (sin Unity en esta sesión).
