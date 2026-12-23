# FIX E2E Esc6 — cliente 3 pierde mesa antes de entrega

## Causa

**Clasificación:** supuesto de la prueba (race de paciencia), no bug de gameplay de "irse sin motivo". El cliente 3 sí agotó paciencia real y ejecutó la salida normal por timeout.

- **Test (síntoma):** `Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs:796` (`ServeAndWaitPayment`) fallaba con `cliente y mesa presentes` porque recibía `customer.assignedTable == null` (el cliente ya había iniciado salida por paciencia).
- **Flujo Esc6:** `Scenario6_ThreeSimultaneous` (líneas ~583-627) sienta 3 clientes, toma 3 comandas y luego sirve **secuencialmente** (cocinar+entregar+cobrar/comer) a 1 y 2 antes de atender a 3. El cliente 3 espera todo ese tramo en `WaitingForFood`.
- **Por qué el boost de paciencia no surtía efecto:** `CustomerController.ConfirmOrderTaken` (`Assets/_Projet/Scripts/Customers/CustomerController.cs:2363-2365`) pone `orderTaken=true` y `currentState=WaitingForFood` al tomar comanda. `TakeOrder` del runner retorna en cuanto ve `WaitingForFood` y el test fijaba `maxPatience/currentPatience=600`. Pero la corrutina `OrderAndEatRoutine` (`CustomerController.cs:1396-1416`) continúa después del `ConfirmOrderTaken` y **recalcula/resetea** la paciencia con `ComputePatienceForRecipe(basePatience, RecipePreparationTime, serviceBufferSeconds=18)` y `currentPatience=maxPatience`. Ese reset ocurría después del valor fijado por el test, dejando la paciencia real (~base+prep+buffer, no 600).
- **Consecuencia en juego:** con paciencia real, `AdvancePatience` (`CustomerController.cs:1822-1838`) la agota durante `WaitingForFood`; `WaitEatPayAndLeave` (`1462-1500`) marca timeout, guarda plato no reclamado, aplica penalización y llama `LeaveRestaurantRoutine()`; este cancela reserva/libera referencia de mesa (`ReleaseTableReference`, `1050-1065`, deja `assignedTable=null`) y luego despawnea al llegar a la salida. Por eso en el momento de servir al cliente 3 ya no tenía mesa.
- **Descartados:** no se observó limpieza/liberación cruzada de mesas ajenas (`Table.CancelCustomerReservation/MarkDirty/FinishCleaning` operan sobre la mesa propia; `WorkerController.ReleaseReservations` solo suelta la reserva propia). `RuntimeLifecycle.IsQuitting` solo tiene guards de teardown/reparent en quit/playmode-exit (`Core/RuntimeLifecycle.cs` y usos en `CustomerController`/`CustomerManager`/`WorkerController`), no se activa durante juego normal.

## Cambio aplicado

Archivo: `Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs`

1. **`MakePatient` pasó a corrutina** y espera 2 frames antes de fijar paciencia, para aplicarse después del reset de `OrderAndEatRoutine` al entrar en `WaitingForFood`. Se actualizaron los call sites (`Esc1`, `Esc7`).
2. **Esc6**: se eliminó el set manual de paciencia (racy) y se usa `yield return MakePatient(m)` tras cada `TakeOrder` y nuevamente antes de cocinar/servir cada cliente (cubre la espera secuencial de los clientes posteriores).
3. **Diagnóstico de fallo**: se agregó `DescribeCustomer(...)` (vivo, estado, paciencia actual/máx, mesaAsignada, mesaArg) y se incluyó en el `Check` de `ServeAndWaitPayment` (`cliente y mesa presentes | ...`) y en el pre-check de pedido vigente de Esc6. Si vuelve a fallar, el informe mostrará el estado del cliente/mesa implicados.

## Validación

- No se ejecutó Unity (prohibido por la tarea). No se tocó arte ni se usó git.
- Cambio limitado al runner E2E (C#); lógica de gameplay no modificada.

## Vuelta 2

### Síntoma observado (servicio_e2e_playmode.txt)

Escenarios 1-5 pasaron. En Esc6, tras pagar cliente 2, el pre-check del cliente 3 mostró:
`vivo=True, estado=Leaving, paciencia=600,0/600,0, mesaAsignada=null, mesaArg=null`.
El cliente 3 ya se había ido por paciencia real antes de ser cocinado/servido.

### Causa (diagnóstico refinado)

El `MakePatient` de la vuelta 1 esperaba 2 frames para aplicarse después del reset de paciencia de `OrderAndEatRoutine`, pero ese reset puede ocurrir más tarde (diálogo/animación). Además, durante el servicio secuencial de Esc6 (cocinar/entregar/cobrar cliente 1 y luego cliente 2), la paciencia real del cliente 3 siguió drenando. Cuando `MakePatient` se reaplicaba antes de cocinar/servir al cliente 3, el cliente ya estaba en `Leaving`: el fix le volvía a poner 600 pero no revirtió el estado (y el log mostraba 600 en un cliente ya saliendo).

### Cambio aplicado

Archivo: `Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs`

1. **Vigilante por frame de paciencia (robusto):** se agregó `patienceProtected` + `PatienceWatchdogTick` enganchado a `EditorApplication.update`. Mientras un cliente protegido esté vivo y en `WaitingForFood` o `WaitingForOrderTaking`, fuerza `maxPatience/currentPatience = 600` en cada frame. Así cubre resets tardíos de `OrderAndEatRoutine` y la espera secuencial de Esc6.
2. **`MakePatient`** ahora registra al cliente en el vigilante (`ProtectPatience`) y **no toca** clientes ya en `Leaving` ni inactivos (no oculta el estado real). Mantiene la espera de 2 frames como primer margen.
3. **Limpieza del vigilante:** `ClearPatienceProtection()` se llama en `Unsubscribe()` y al terminar Esc3/Esc6 (y se poda automáticamente al detectar clientes nulos/inactivos).
4. **Uso del vigilante en otros puntos del runner (sin cambiar gameplay):** Esc3 pasó de set manual de paciencia a `yield return MakePatient(m)` (misma intención, protegida por el vigilante); Esc5 (preparación de snapshot) también usa `MakePatient` en lugar del set manual.
5. **Diagnóstico conservado:** `ServeAndWaitPayment` sigue reportando `DescribeCustomer` en el fallo `cliente y mesa presentes` (sin cambios).

### Validación (vuelta 2)

- No se ejecutó Unity (prohibido). No se tocó arte ni se usó git.
- Cambio limitado al runner E2E; lógica de gameplay intacta. Compilación no verificada en Unity por restricción de la tarea, pero el diff es C# válido (tipos/métodos existentes: `EditorApplication`, `CustomerState`, `ContainsReference`).
