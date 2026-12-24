# REV_AYUDANTE_TAREAS — Revisión de QA_AYUDANTE_TAREAS (Antigravity)

## Alcance revisado
- Reporte: `Reports/L4_12/AGY/QA_AYUDANTE_TAREAS.md` (H1-H5).
- Código inspeccionado: `Assets/_Projet/Scripts/Workers/WorkerController.cs`, `Assets/_Projet/Scripts/Managers/WorkerManager.cs`, `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`, `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`, `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`.
- Pruebas inspeccionadas: `Assets/_Projet/Scripts/Core/Editor/AyudanteTareasEditModeTests.cs`.
- Restricciones respetadas: no ejecuté Unity; no usé git commit/push/reset/checkout/clean/stash/add; no borré archivos; no toqué arte/escenas/QuestSO original/SaveData/fórmulas de precios o tiempos; no toqué `CookingStation`, `CookStationUI` ni `DishInstance`. No cambié firmas públicas.

## Verificación por punto solicitado

### 1) Suscripción/desuscripción (fugas / objetos destruidos)
- `WorkerManager.Start()` cachea `RestaurantOperatingManager.Instance` en `subscribedOperatingManager`, hace `-=` defensivo y luego `+= HandleOperatingPhaseChanged` (líneas 46-51).
- `WorkerManager.OnDestroy()` hace `-=` sobre `subscribedOperatingManager`, pone la referencia a `null`, desuscribe save events, libera helper data y limpia `Instance` solo si `Instance == this` (líneas 60-74).
- `HandleOperatingPhaseChanged` solo actúa en `RestaurantOperatingState.Closed` y delega a `ReleaseAllWorkerReservations()` (líneas 76-82), que itera `activeWorkers` con null-check antes de llamar `ReleaseReservations()`.
- `RestaurantOperatingManager.OnOperatingPhaseChanged` es evento de instancia (no estático), por lo que R34 no aplica aquí.
- **Resultado:** no vi fuga de suscripción ni llamada sobre objeto destruido en la ruta revisada. La desuscripción existe en `OnDestroy` (cumple el criterio pedido "OnDisable u OnDestroy"). No hice cambios.

**Observación menor (no bug confirmado):** la suscripción depende de que `RestaurantOperatingManager.Instance` ya exista en `Start()`; si el orden de ejecución dejara la instancia nula en ese momento, no habría retry. No lo cambié porque no confirmé fallo real en la escena/proyecto y una corrección de ciclo de vida tocaría comportamiento más amplio.

### 2) Cerrar restaurante no pierde un plato listo para siempre
- `ReleaseReservations()` (WorkerController) detiene la rutina, invalida `activeTaskRoutine` antes de `StopCoroutine` (evita doble liberación por el `finally` de `RunTaskRoutine`), captura reserva de plato/orden/mesa de entrega y limpia flags.
- Si el plato estaba reservado en mostrador pero aún no recogido (`currentlyReservedDish`): limpia `dish.isReserved` y `order.isDeliveryReserved` antes de evaluar conservación; solo envía a `PreservationManager.StorePreparedDish(...)` cuando la orden quedó abandonada (`!IsDeliveryOrderStillValid(...)`), el plato sigue en `DeliveryCounter.readyDishes`, ya no se necesita y puede almacenarse. Si la orden sigue válida, no lo conserva en frío: el plato queda en mostrador, desreservado y disponible para reasignación.
- Si el ayudante ya llevaba el plato en mano (`carryingDish`): intenta devolverlo al mostrador (`AddDish`/`ForceAddOverflowDish`) o, si no hay mostrador, reembolsa ingredientes y destruye el objeto (ruta preexistente de seguridad). No se elimina silenciosamente por cierre.
- Si estaba bajo control de cocina (`KitchenActor`): cancela tarea y, si queda `CarriedDish`, lo devuelve al mostrador.
- `RestaurantOperatingManager` dispara `Closed` solo cuando ya no hay clientes activos (`CompleteCloseIfEmpty`), por lo que el caso normal de cierre no deja pedidos activos esperando entrega; aun así, la liberación deja el plato físico en mostrador/preservación según validez.
- **Resultado:** no encontré ruta real donde el cierre pierda para siempre un plato listo por esta corrección. No hice cambios.

### 3) El ayudante no roba un plato que el jugador ya tiene en la mano / reservado
- Lado ayudante (`WorkerController.FindMatchingOrderAndDish`): exige `!order.isServed && !order.isDeliveryReserved` y `!readyDish.isReserved`; reserva plato y orden de forma síncrona antes de iniciar la corrutina.
- Lado jugador/KitchenActor (`TryFindReadyOrder`): exige `!candidate.isServed && !candidate.isDeliveryReserved` y `!dish.isReserved`; marca `order.isDeliveryReserved = true` y `dish.isReserved = true` de forma síncrona antes del pickup.
- `DeliveryCounter.TakeReservedDish` solo entrega el plato al dueño real de la reserva (`KitchenActor.OwnsDishReservation` / `WorkerController.OwnsDishReservation`) y requiere que siga reservado.
- Si el jugador ya tiene el plato en la mano, ya no está en `readyDishes`; además la validación de ruta del ayudante exige `counter.readyDishes.Contains(targetDish)`.
- **Resultado:** no vi carrera/robo real en el flujo revisado (ejecución single-threaded Unity). No hice cambios.

### 4) Pruebas restauran singletons en TearDown
- `AyudanteTareasEditModeTests.SetUp()` captura y pone a `null` los singletons de `DeliveryCounter`, `PreservationManager` y `WorkerManager`, y captura `RuntimeLifecycle.quitting`.
- `TearDown()` destruye objetos creados y luego restaura todos los campos estáticos capturados (`previousStatics`), incluyendo singletons y `RuntimeLifecycle.quitting`.
- Los tests crean instancias con `AddComponent` y/o invocan `Awake` según necesitan; los Awake de singleton quedan cubiertos porque el valor previo se restaura al final de TearDown.
- **Resultado:** la restauración de singletons pedida está presente. No hice cambios.

## Revisión de H1-H5 (reporte)
- **H1 (MiseEnPlace sin retorno temprano bloqueante):** verificado en código: entrega/recogida antes de MiseEnPlace y si `TryExecuteNextMiseEnPlaceStage()` falla ya no retorna, continúa a toma de orden/limpieza/cocina/prep.
- **H2 (sin BuildManager / estado desincronizado):** `EnumerateActiveTables()` combina `BuildManager.activeFurniture` y `Table.ActiveTables` sin duplicados; `FindDirtyTable` excluye `TableState.Cleaning`; `TickWork` libera reservas y reevalúa si quedó en estado no idle sin tarea.
- **H3 (reserva de entrega al interrumpir antes de pickup):** `currentlyReservedDeliveryTable` se usa para validar; se limpian flags de plato/orden antes de consultar `IsRecipeStillNeeded`.
- **H4 (cierre restaurante):** suscripción en `WorkerManager` y liberación de reservas al recibir `Closed`.
- **H5 (exclusión mutua y mesa correcta):** flags de reserva y validación de coincidencia de mesa/cliente/receta presentes.

## Compilación
- Intenté ejecutar `python Reports/Dispatch/precompila.py` según lo pedido, pero este entorno no expone una herramienta shell para correr procesos (el subagente disponible no tiene bash/shell y `execute` es runtime JS confinado sin acceso a proceso/FS). No ejecuté Unity.
- No realicé cambios de código, por lo que no introduje regresiones de compilación por edición propia. **Compilación precompila.py: NO EJECUTADA en este entorno (falta shell/tooling de proceso).**

## Conclusión
- No encontré bug real en los puntos solicitados (suscripción/desuscripción, pérdida de plato listo al cerrar, robo de plato reservado/en mano del jugador, restauración de singletons en TearDown).
- **No se aplicaron cambios de código ni nuevas pruebas.** Solo se genera este informe.
