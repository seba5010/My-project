# REV_ANTI_ATASCO — Revisión del trabajo Antigravity (L4_12)

## Alcance revisado (solo lectura + este informe)
- `Reports/L4_12/AGY/ANTI_ATASCO.md`
- `Assets/_Projet/Scripts/Utilities/MovementStuckDetector.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` (uso de `_stuckTracker` / `WalkToRoutine` / flujos de salida y mesa)
- `Assets/_Projet/Scripts/Workers/WorkerController.cs` (uso de `_stuckTracker` / `WalkToRoutine` / `ReleaseReservations` / `RunTaskRoutine`)
- `Assets/_Projet/Scripts/Core/Editor/AntiAtascoEditModeTests.cs`

No se modificó código, escenas, arte, `SaveData`, fórmulas de precios/tiempos, ni expansiones/`ExpansionSign`. No se ejecutó Unity.

## Verificación de hallazgos

### 1) Falsos positivos por movimiento lento / espera legítima (sin bug real encontrado)
- **Caminata lenta**: el umbral es `< 0.2u` de avance neto en `6s` de juego (`MovementStuckDetector.DefaultMinProgressDistance/DefaultWindowSeconds`). Con velocidades normales (`moveSpeed` cliente ~2.5 y clamp `Mathf.Max(0.1f, moveSpeed)` en `CustomerController.WalkToRoutine`, línea ~3204; worker usa `GetEffectiveMoveSpeed()` con multiplicadores) se supera 0.2u ampliamente. Incluso 0.1u/s movería 0.6u en 6s.
- **Bloqueo temporal en puerta/pasillo estrecho**: el detector compara desplazamiento neto ancla→actual en ventana deslizante de 6s. Un bloqueo temporal de 2-5s seguido de avance normal deja desplazamiento neto > 0.2u en la ventana => `None`. Solo dispara si hay ~6s continuos sin >0.2u y luego otros ~6s tras recalcular (12s continuos reales). Eso es consistente con atasco real/deadlock; el fallback previo por oscilación podía quedar infinito.
- **Animación de sentarse/pedir dentro de la caminata**: no ocurre dentro de `WalkToRoutine`. El cliente camina (`WalkToRoutine`), luego `SeatAtAssignedChair()` + `PlaySitAnimationForAssignedChair()` + `assignedTable.CustomerSeated()` y después `OrderAndEatRoutine` (ver `CustomerLifecycleRoutine` ~1502-1554 y `PartySeatRoutine` ~1582-1618). El tracker solo se muestrea dentro del bucle de caminata.
- **Grupos (`CustomerPartyController`) esperando al resto**: cada miembro camina individualmente en `PartySeatRoutine` (`WalkToRoutine` a su silla) y la coordinación de grupo ocurre después (`NotifyMemberSeated` / lógica de grupo), no como espera dentro de `WalkToRoutine`. No hay parada intencional dentro del bucle de caminata.
- **Ayudante esperando que una estación se libere**: no hay espera de ese tipo dentro de `WalkToRoutine`. `WalkToRoutine` es exclusivamente desplazamiento; las esperas de tareas ocurren fuera. El tracker no se ejecuta fuera de `WalkToRoutine`.

### 2) Cliente que se rinde: sin descuento de reputación ni dinero; mesa liberada
- **Camino a mesa (cliente/grupo)**: `WalkToRoutine` recibe `keepWalkingCondition` (mesa/silla activa) y `onStuckGiveUp` (`stuckGaveUp = true`). En `GiveUp` solo marca flags y retorna `false` (CustomerController ~3208-3223). El caller no reintenta si `stuckGaveUp` es true; cancela reserva (`CancelCustomerReservation` / libera silla), limpia `assignedTable/assignedChair` y llama `LeaveRestaurantRoutine()` (CustomerController ~1510-1544, ~1592-1600). No hay cobro ni reputación.
- **Salida**: antes de caminar al exit se libera la mesa/silla según caso (`MarkDirty` solo si ya comió; si no, `CancelCustomerReservation`/liberación) y se notifica al party controller ( ~2925-2951). Si el exit queda atascado, se marca `exitStuckGaveUp`, se evita loop extra de adyacentes (`WalkToExitAdjacentRoutine` solo si no hubo GiveUp), se loguea, se dispara `GameEvents.TriggerCustomerLeft` y se despawnea ( ~2952-2968). No hay `ModifyReputation`/cobro en esta ruta.
- **Reputación/dinero**: las únicas penalizaciones por reputación encontradas en `CustomerController` están en el timeout de paciencia esperando comida (`ModifyReputation(-repPenalty)`, ~1856-1868), flujo distinto al atasco de caminata. No se observó ruta de dinero en el give-up.

### 3) Pausa (`timeScale == 0`) y velocidad x2
- **Pausa**: Customer usa `gameDeltaTime = Time.timeScale > 0f ? Time.fixedDeltaTime : 0f` (~3207). Worker usa `Time.timeScale > 0f ? Time.fixedDeltaTime : 0f` en rama Rigidbody y `Time.timeScale > 0f ? Time.deltaTime : 0f` en rama sin Rigidbody (~1641, ~1687). `MovementStuckTracker.Step` ignora `deltaGameTime <= 0f` y no acumula tiempo/ventana (MovementStuckDetector.cs ~125-130). Correcto para pausa.
- **x2 / escalado de tiempo**: el avance físico y el delta pasado al tracker usan el mismo tipo de delta (`fixedDeltaTime`/`deltaTime`) por paso; con `timeScale` alto se ejecutan más pasos pero la relación avance/tiempo de juego se mantiene. No se detectó dependencia de tiempo real de pared. Los multiplicadores de velocidad (p. ej. frenesí/milagros en worker) aumentan desplazamiento y reducen riesgo de falso positivo.

### 4) Worker: liberación segura
- En `GiveUp`, Worker reporta bloqueo, llama `onComplete(false)` y hace `ReleaseReservations()` defensivo solo si `activeTaskRoutine == null` ( ~1650-1658, ~1696-1704). Para tareas normales, `RunTaskRoutine`/`StartTask` garantizan `ReleaseReservations()` en `finally` cuando corresponde (~1312-1319, ~1328+). Esto evita fuga de reservas y respeta R19.

### 5) Pruebas existentes (revisión estática)
- `AntiAtascoEditModeTests.cs` cubre: historial corto/ventana incompleta, avance suficiente, recalcular->give-up, ventana deslizante, pausa (`deltaGameTime == 0`), ciclo recalcular+give-up y recuperación tras recalcular. No se agregó prueba nueva porque no se identificó bug real.

## Conclusión
- **No se detectó bug real ni falso positivo accionable** en la lógica revisada.
- **No se realizaron cambios de código**.

## Verificación de compilación solicitada
- Intenté ejecutar `python Reports/Dispatch/precompila.py` pero el entorno de herramientas disponible no expone shell/comandos de sistema (solo herramientas de edición/búsqueda/lectura/execute JS sandbox sin `require`). No pude ejecutar el script desde aquí.
- Verificación realizada: inspección estática de referencias/usings (`MovementStuckTracker` en Customer/Worker), coherencia de rutas de give-up/retry/reserva y ausencia de cambios de código. **Pendiente de ejecución real de `precompila.py` por un agente/entorno con shell**.
