# FIX_AYUDANTE_RUTINAS — H06 / H07 / H08

- **Proyecto**: Villa del Chef
- **Fecha**: 2026-12-21
- **Archivo corregido**: `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- **Tests**: `Assets/_Projet/Scripts/Core/Editor/WorkerTaskSafetyEditModeTests.cs`
- **Método**: revisión estática y cambios de código. **No se ejecutó Unity**, no se compiló ni se corrió ningún test.

## H06 · ReturnDishRoutine sin mostrador
- `ReturnDishRoutine` ya no espera indefinidamente: si `DeliveryCounter.Instance` es nulo intenta conservar el plato (`TryPreserveCarriedDish`) y termina.
- Tras caminar se revalida el mostrador (`counter != DeliveryCounter.Instance`), de modo que si se destruye durante el trayecto el bucle sale en vez de lanzar `NullReferenceException`.
- La limpieza final de la tarea (`FinishTask` → `ReleaseReservations`) deposita el plato en el mostrador si existe, o reembolsa los ingredientes al inventario y destruye el plato.

## H07 · Excepción en corrutina deja reservas huérfanas
- `RunTaskRoutine` conduce la tarea y sus iteradores hijos dentro de `try/finally`: al completarse o abortar por excepción se dispone la pila de iteradores y se invoca `onFinished` → `FinishTask` → `ReleaseReservations`.
- `ReleaseReservations` detiene y dispone la tarea activa antes de limpiar (evita doble liberación) y aplica R19: limpia `isCleaningReserved` e `isOrderTakingReserved`, resuelve el plato transportado y llama `KitchenActor.CancelTask` si está ocupado.

## H08 · StopCoroutine del padre no detenía la caminata hija
- Las caminatas (`WalkToRoutine`) se ejecutan anidadas en la misma corrutina padre mediante la pila de iteradores de `RunTaskRoutine`, en lugar de `StartCoroutine` independiente.
- Al cancelar (p. ej. `CancelOrderTakingIfTargeting` → `ReleaseReservations`) se dispone la tarea padre y con ella la caminata hija, que deja de mover el `Rigidbody2D`.

## Tests EditMode agregados
`WorkerTaskSafetyEditModeTests.cs` (usa la API pública `RunTaskRoutine`, `ReturnDishRoutine`, `ReleaseReservations`, `TryReserveOrderTaking` e `IsAvailableForKitchenCommand`):
1. **H06**: sin mostrador, la rutina termina, el plato se reembolsa (3 ingredientes) y la mesa queda libre.
2. **H07**: una tarea que lanza excepción ejecuta `onFinished`, libera la reserva y vuelve a `Idle` disponible.
3. **H08**: detener/disponer la tarea padre detiene y dispone el iterador hijo (su `finally` se ejecuta) y ejecuta la limpieza final.

## Notas
- Cambio auxiliar: `DestroyCarriedDishObject` usa `DestroyImmediate` fuera de PlayMode para que las pruebas EditMode no emitan el error de `Destroy` en modo edición; en juego el comportamiento es idéntico (`Destroy`).
- No se tocaron `RestaurantBootstrap.cs` ni `CustomerManager.cs`, ni arte, escenas o assets. Sin operaciones de git (commit/push/reset/checkout/clean/stash/add).
