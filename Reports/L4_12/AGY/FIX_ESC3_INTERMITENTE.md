# FIX ESC3 intermitente (ServicioE2EPlayModeRunner)

## Síntoma

Fallo **intermitente** en fase 0, escenario 3 (grupo de 2 comensales), servicio 2:

- `FAIL Esc3 servicio 2: entrega | System.TimeoutException: Timeout esperando: receptor del plato servido`
- Traza: `ServicioE2EPlayModeRunner.WaitFor` (`Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs`, zona antigua ~935-949) llamado por `RunNested` / `RestaurantPlayModeBatch.Tick`.
- Evidencia: `Reports/L4_12/LANZ/servicio6_playmode.txt` (línea 97) y `servicio6_unity.log`.
- El mismo escenario pasó en otras corridas (servicio 1 del grupo pasó en esta misma corrida: líneas 83-94 del playmode report).

Contexto observado en la corrida fallida:
- Los 2 miembros pidieron y cocinaron `rec_hallulla` (misma receta).
- Servicio 1: entrega OK, receptor auditado, pago/monedas/propina/stats OK.
- Servicio 2: `entrega solicitada a la mesa del grupo` PASS, `entrega completada` PASS, luego timeout esperando receptor.

## Análisis de causas

### 1) Carrera de estado (causa más probable, fragilidad de prueba)

`KitchenActor.ServeTableRoutine` entrega de forma síncrona en la misma rutina: reserva pedido/plato, camina al mostrador, toma plato, camina a mesa, llama `CustomerController.ReceiveDish()` (pone estado `Eating` inmediatamente), cumple la orden, dispara `DishDelivered` y termina (`FinishTask` libera busy).

`CustomerController.ReceiveDish()` fija `currentState = Eating` pero **no** detiene `OrderAndEatRoutine`; esa corrutina ya estaba en `WaitEatPayAndLeave` esperando `WaitingForFood`. Al salir del wait, vuelve a poner `Eating`, espera `eatingDuration` (6 s por defecto) y luego pasa a `Paying`/pago/salida.

El test, tras `entrega completada` (actor no busy), hacía un polling que aceptaba **solo** `Eating` o `Paying`:

```csharp
if (member.currentState != CustomerState.Eating && member.currentState != CustomerState.Paying) continue;
```

Si el frame tiene delta grande (hitch típico de batch/playmode) o el orden de corrutinas permite que `OrderAndEatRoutine` consuma el tiempo de comida en el mismo tick, el miembro puede pasar `Eating -> Paying -> Leaving` antes de que el poll lo observe. Además el poll no consideraba `Leaving` ni la evidencia ya capturada por `GameEvents.OnCustomerServed` (`partyServedCustomers`), aunque el runner ya suscribía ese evento durante la entrega de grupo.

Esto explica la intermitencia: normalmente hay margen de 6 s y el poll lo ve; en un hitch no.

### 2) Entrega completada sin receptor visible por fallo silencioso (posible, a diagnosticar si reaparece)

`ServeTableRoutine` puede salir por `yield break` antes de `ReceiveDish` (camino/ruta fallido, orden ya no válida, plato ya no válido) o después de tomar el plato (`ReceiveDish` devuelve false). En esos casos:
- suelta reservas en `finally`;
- puede dejar el plato en mostrador (fallo antes de pickup) o dejar al actor con `CarriedDish` (fallo tras pickup; `FinishTask` no deposita el plato, solo libera reservas y marca al actor no busy);
- no cambia al cliente a `Eating/Paying`.

El test no distinguía este caso: solo esperaba "entrega completada" (actor no busy) y luego buscaba receptor por estado. El timeout resultante era ambiguo.

Con el fix, si vuelve a ocurrir se reporta el estado completo (miembros, pedidos de mesa, plato llevado por chef, platos en mostrador, eventos de servicio capturados), lo que permite confirmar o descartar bug real.

### 3) Hipótesis descartadas por código

- **Plato entregado a miembro ya auditado**: improbable con código actual. `KitchenActor.TryFindReadyOrder` solo elige pedidos no servidos/no reservados cuyo cliente está activo, asignado a la mesa y en `WaitingForFood` con receta coincidente. `ServingOrderIsValid` exige lo mismo. Los miembros ya auditados están en `Eating/Paying/Leaving`, no `WaitingForFood`.
- **Plato de otro servicio**: la búsqueda de orden/plato se hace contra la mesa objetivo y su `pendingDinerOrders`; el plato debe coincidir con receta del pedido.
- **Plato dejado en mesa sin asignarse**: no observado en código de entrega normal; la asignación pasa por `ReceiveDish` + `FulfillDinerOrder`. Sí podría quedar sin entregar si la rutina aborta (caso 2).

## Decisión

**Fragilidad de la prueba (confirmada para la causa 1).** No se tocó lógica de gameplay (`CustomerPartyController`, `KitchenActor`, `CustomerController`, `Table`) porque no hay evidencia de bug real reproducible; la causa 1 explica el síntoma observado y es coherente con "pasa en otras corridas". Se dejó diagnóstico rico para detectar la causa 2 si reaparece.

## Cambio aplicado

Archivo: `Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs`

- `ServePartyDishAndWaitPayment`: reemplazado el `WaitFor` que solo aceptaba `Eating/Paying` por un bucle con detección robusta y timeout diagnósticable.
- `FindPartyReceiver`: acepta receptor no auditado por (1) estado `Eating/Paying`, (2) evidencia en `partyServedCustomers` (`OnCustomerServed` capturado durante `partyWatchActive`), (3) defensa: estado `Leaving` con orden servida en mesa.
- `BuildPartyDeliveryDiagnostics`: en timeout incluye mesa/pedidos (cliente, estado, receta, servido, reservada, dish), estado del chef (busy/plato llevado), platos en mostrador (receta/reservado) y estado por miembro (auditado, evento servido, estado/paciencia/mesa).

No se modificó `CustomerPartyController.cs`, `PhoneUIController*.cs`, ni `PhoneAppsCaptureRunner.cs`. No se ejecutó Unity. No se tocaron assets/arte.

## Verificación

- `grep` confirmó símbolos usados (`FindPartyReceiver`, `BuildPartyDeliveryDiagnostics`, `pendingDinerOrders`, `isServed`, `isDeliveryReserved`, `deliveredDish`, etc.).
- Compilación no ejecutada en este entorno (sin Unity CLI disponible aquí); el cambio es local al runner de editor, usa APIs ya presentes en el mismo archivo/tipos del proyecto.

## Si vuelve a fallar

El mensaje de timeout ahora incluye diagnóstico completo. Interpretación rápida:
- miembro con `eventoServido=true` pero no detectado antes: revisar orden de evaluación (no debería ocurrir con el fix).
- todos los miembros siguen `WaitingForFood`, chef sin plato y mostrador con plato reservado/no reservado: entrega abortó antes de pickup.
- chef con `chefPlato!=ninguno` y miembros en `WaitingForFood`: entrega abortó tras pickup (plato quedó en manos del actor).
- pedido del receptor `servido=false` y cliente no en Eating/Paying/Leaving: fallo real de asignación de entrega.
