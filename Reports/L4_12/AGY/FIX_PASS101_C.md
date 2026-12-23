# FIX_PASS101_C — QaAyudanteEditModeTests.TryReserveOrderTaking_RejectsDestroyedOrMismatchedTargets

## Falla reportada
- Prueba: `Assets/_Projet/Scripts/Core/Editor/QaAyudanteEditModeTests.cs`
- Caso: `TryReserveOrderTaking_RejectsDestroyedOrMismatchedTargets`
- Línea: 126
- Mensaje: `No debe iniciar toma de orden si el cliente no está esperando toma de orden.`

## Investigación (código real)

### WorkerController.TryReserveOrderTaking
`Assets/_Projet/Scripts/Workers/WorkerController.cs` (línea ~1453) validaba:
- worker activo/disponible (`isActiveAndEnabled`, `IsAvailableForKitchenCommand`)
- mesa/cliente no nulos y activos
- mesa no reservada para orden/limpieza
- `customer.assignedTable == table`

Pero **no validaba** `customer.currentState == CustomerState.WaitingForOrderTaking`.

### Guardia en runtime existente
El mismo `WorkerController` sí exige ese estado en la rutina real:
- `CanTakeOrder(...)` retorna `false` si `customer.currentState != CustomerState.WaitingForOrderTaking` (línea ~1498).
- `FindNextOrderTakingTask()` solo selecciona clientes obtenidos por `Table.GetCustomerWaitingForOrderTaking()` (que filtra por `WaitingForOrderTaking`).
- `Table.GetCustomerWaitingForOrderTaking()` / `HasPendingOrderToTake` también usan `CustomerState.WaitingForOrderTaking`.

### Estado del cliente (EditMode)
`CustomerState` por defecto es `Entering` (`CustomerController.currentState = CustomerState.Entering`). En EditMode no corren Awake/Start/OnEnable, pero la prueba sí asigna explícitamente el estado cuando corresponde (`WaitingForOrderTaking` y luego `WaitingForFood`), por lo que la preparación del estado es válida.

## Diagnóstico
- **No era preparación incorrecta de la prueba.** La prueba prepara correctamente el estado.
- **Bug real/omisión defensiva en código**: `TryReserveOrderTaking` permitía reservar una toma de orden aunque el cliente ya no estuviera en `WaitingForOrderTaking`, lo que podía dejar una reserva inválida (mesa reservada / worker caminando) hasta que `CanTakeOrder` la rechazara más tarde.

## Corrección mínima aplicada

### 1) `Assets/_Projet/Scripts/Workers/WorkerController.cs`
Se agregó la validación de estado en `TryReserveOrderTaking`:
- Rechaza si `customer.currentState != CustomerState.WaitingForOrderTaking`.

Esto alinea la entrada de reserva con la guarda runtime (`CanTakeOrder`) y con la selección de candidatos.

### 2) `Assets/_Projet/Scripts/Workers/Editor/WorkerLifecycleEditModeTests.cs` (ajuste mínimo de preparación)
Al revisar usos con `grep` de `TryReserveOrderTaking` en `Assets/_Projet/Scripts/Workers/`, encontré que `PauseSaveReloadThenReplaceAndFire_OneFriendNoStaleReservations` reservaba sin fijar `customer.currentState = CustomerState.WaitingForOrderTaking` (dependía del guardado permisivo anterior). Como el guardado correcto ahora valida estado, se añadió la línea de preparación de estado antes de la primera reserva. No cambia la intención del test (sigue probando lifecycle/reconcile/fire sin reservas stale).

## Verificaciones realizadas
- `grep` de `TryReserveOrderTaking`: usos en `WorkerController.cs` (definición + llamada interna tras selección válida) y en tests Editor (`QaAyudanteEditModeTests.cs`, `WorkerLifecycleEditModeTests.cs`).
- `grep` de `CustomerState.WaitingForOrderTaking`: confirma que la semántica de "pendiente de tomar orden" es el estado canónico usado por Table/Customer/Worker.
- No se cambió SaveData, precios/tiempos, escenas, arte ni QuestSO.
- No se usó `GetInstanceID`.
- Cambio mínimo, sin tocar firmas públicas.

## Archivos tocados (permitidos)
- `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- `Assets/_Projet/Scripts/Workers/Editor/WorkerLifecycleEditModeTests.cs`
- `Reports/L4_12/AGY/FIX_PASS101_C.md`

## Pendientes / notas
- No ejecuté Unity (por instrucción). Claude debe correr las pruebas.
- No se detectaron otros callers runtime fuera de `WorkerController` que requieran ajuste; la búsqueda interna de candidatos ya entrega clientes en `WaitingForOrderTaking`.
