# Informe ANTI_ATASCO (`02_Restaurant`)

## 1. Diagnóstico de Estados de Movimiento y Riesgos de Atasco

Tras revisar `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Workers/WorkerController.cs` y `Assets/_Projet/Scripts/Utilities/GridPathfinding.cs`:

### Estados de movimiento
- **`CustomerController` (`CustomerState`)**:
  - `WalkingToTable` (flujo solitario en `CustomerLifecycleRoutine` y grupal en `PartySeatRoutine`)
  - `Leaving` (`LeaveRestaurantRoutine` y `WalkToExitAdjacentRoutine`)
- **`WorkerController` (`WorkerState`)**:
  - `WalkingToCounter` (`DeliveryTaskRoutine`)
  - `DeliveringToTable` (`DeliveryTaskRoutine`)
  - `WalkingToDirtyTable` (`CleaningTaskRoutine`)
  - `ReturningDish` (`ReturnDishRoutine`)
  - `WalkingToTakeOrder` (`TakeOrderTaskRoutine`)
  - `ReturningToIdle` (retorno al punto `idleGridPos` al finalizar o cancelar subtareas)

### Escenarios donde un personaje podía quedar bloqueado o sin salida válida
1. **Ruta nula (`GridPathfinding.FindPath == null`)**: si el origen/destino queda fuera de la grilla o completamente encerrado sin celdas transitables en el perímetro (`GetPerimeterWalkableNeighbors` / `GetContiguousUnwalkablePerimeter` vacío).
2. **Destino ocupado por un mueble recién colocado en modo construir**: si durante la caminata el jugador coloca un mueble sobre la celda objetivo o bloquea el pasillo, la ruta en curso deja de ser válida; además, pequeñas oscilaciones físicas (`>= 0.003` u) reiniciaban el contador local `stalledFor` en `WalkToRoutine`, impidiendo detectar un atasco prolongado.
3. **Silla o mesa destruida/desactivada mientras camina**: `CustomerController.WalkToRoutine` solo recibía `Vector2Int chairGrid` y no verificaba durante el trayecto si `assignedTable` y `assignedChair` seguían activos (`isActiveAndEnabled`), pudiendo caminar hasta una casilla inválida o fallar al intentar sentarse.
4. **Puerta bloqueada o rama sin `Rigidbody2D`**: en `WorkerController.WalkToRoutine`, la rama `else` (`rb == null`) no tenía control de `stalledFor`, y en colisiones dinámicas repetidas frente a una puerta bloqueada el personaje podía agotar o reiniciar micro-avances sin progresar realmente.

---

## 2. Solución Implementada

### Lógica pura y testeable (`Assets/_Projet/Scripts/Utilities/MovementStuckDetector.cs`)
- `StuckDecision` (`None`, `Recalculate`, `GiveUp`) y `PositionTimeSample` (`Position`, `Time`).
- `MovementStuckDetector.EvaluateHistory(...)`: método estático puro que evalúa un historial cronológico de posiciones y tiempos de juego:
  - Ventana de **6 segundos** de tiempo de juego (`DefaultWindowSeconds = 6f`).
  - Umbral mínimo de avance de **0.2 unidades** (`DefaultMinProgressDistance = 0.2f`).
  - Hasta **1 recálculo** (`DefaultMaxRecalculations = 1`) antes de devolver `StuckDecision.GiveUp`.
- `MovementStuckTracker`: encapsula la ventana deslizante incremental y respeta la pausa del juego ignorando pasos con `deltaGameTime <= 0f`.

### Integración en `CustomerController.cs`
- Se integró `_stuckTracker` en `WalkToRoutine` usando `Time.timeScale > 0f ? Time.fixedDeltaTime : 0f` para respetar la pausa.
- Al no avanzar más de `0.2` unidades en `6` segundos de juego, fuerza un recálculo de ruta (`GridPathfinding.FindPath`) una vez.
- Si vuelve a fallar (`GiveUp`), o si la mesa/silla asignada fue destruida/desactivada (`keepWalkingCondition`), aborta el desplazamiento sin reintentos extra:
  - En `WalkingToTable`, libera mesa y silla (`CancelCustomerReservation` / `SetOccupied(false)`) y ejecuta `LeaveRestaurantRoutine()` de forma ordenada, **sin cobrar ni descontar reputación**.
  - En `Leaving`, evita bucles adicionales en `WalkToExitAdjacentRoutine` y completa la salida (`TriggerCustomerLeft` + `DespawnCustomer`).

### Integración en `WorkerController.cs`
- Se integró `_stuckTracker` en `WalkToRoutine` tanto en la rama con `Rigidbody2D` (`Time.fixedDeltaTime`) como en la rama `else` sin `Rigidbody2D` (`Time.deltaTime`), respetando `Time.timeScale > 0f`.
- Ante el primer atasco de `6` segundos (`Recalculate`), reporta `BlockReason.PathBlocked` y recalcula la ruta una vez.
- Si persiste el atasco (`GiveUp`), finaliza la caminata con `onComplete(false)` para que `RunTaskRoutine` ejecute `ReleaseReservations()` (y llama a `ReleaseReservations()` directamente si `activeTaskRoutine == null`), cumpliendo la regla **R19**.

---

## 3. Pruebas EditMode

Se agregó `Assets/_Projet/Scripts/Core/Editor/AntiAtascoEditModeTests.cs` con 7 pruebas unitarias sobre `MovementStuckDetector.EvaluateHistory` y `MovementStuckTracker`:
- Historial vacío / insuficiente / ventana menor a 6s -> `None`.
- Avance mayor a `0.2` unidades en 6s -> `None`.
- Estancamiento `<= 0.2` unidades en 6s -> `Recalculate` (con 0 recálculos) y `GiveUp` (con 1 recálculo).
- Ventana deslizante tras avance inicial normal.
- Respeto de pausa (`deltaGameTime == 0f`).
- Ciclo completo: avance -> atasco 6s (`Recalculate`) -> segundo atasco 6s (`GiveUp`).
- Recuperación cuando el personaje retoma el avance tras recalcular.

---

## 4. Verificación

Ejecutado `python Reports/Dispatch/precompila.py` (sin ejecutar Unity):
- `Assembly-CSharp`: **0 errores** (7 archivos nuevos)
- `Assembly-CSharp-Editor`: **0 errores** (108 archivos nuevos)
- `Jugador-PC`: **0 errores** (7 archivos nuevos)
- `Jugador-Android`: **0 errores** (7 archivos nuevos)

*Nota*: No se ejecutó Unity ni el Unity Test Runner (por restricción de la tarea), por lo que las pruebas EditMode quedan verificadas a nivel de compilación en las 4 configuraciones. No se modificaron `PauseMenuUI`, `HUDController`, `SaveData`, velocidades, paciencia, precios ni escenas/arte.
