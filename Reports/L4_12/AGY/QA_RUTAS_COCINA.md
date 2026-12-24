# QA_RUTAS_COCINA — Auditoría de Movimiento de Jugador y Ayudante en Cocina 16×6 (`02_Restaurant`)

**Fecha**: 2026-12-24
**Alcance**: `WorkerController`, `PlayerController`, `KitchenActor`, `GridPathfinding`, `GridManager`, `KitchenLayoutPlan` y `DoorController` (sin modificar velocidades, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, fórmulas de economía ni escenas/arte).

---

## 1. Resultados de la Auditoría por Criterio (Regla R15)

| # | Criterio Auditado | Estado | Hallazgo / Verificación |
|---|-------------------|--------|-------------------------|
| 1 | **Ayudante llega a cada estación por su casilla de acceso sin atravesar muebles** | OK | `KitchenLayoutPlan.Slots` ubica las estaciones en `y=1` (sur) y `y=5` (norte) dejando el corredor `y=2..4` libre. `GridPathfinding.FindPath(start, targetObject)` resuelve `CurrentSizeX`/`CurrentSizeY` y busca el perímetro ortogonal transitable sin atravesar celdas ocupadas. |
| 2 | **No se queda atascado en la puerta de vaivén `(13,6)` ni en el pasillo central `y=2..4`** | OK | `DoorController` configura su `BoxCollider2D` como `isTrigger = true` y `BuildManager` asigna `blocksWalkability = false` a puertas. `KitchenPartitionGridSync` solo bloquea colliders sólidos `Wall_Kitchen_Partition_*`, manteniendo `(13,6)` y `y=2..4` transitables. |
| 3 | **Jugador y ayudante no se bloquean mutuamente en el pasillo** | **Bug corregido** | Ni `PlayerController` ni `WorkerController` ignoraban colisiones `Physics2D` entre sí ni entre ayudantes activos (a diferencia de `CustomerController.IgnoreStaffCollisions`). Al usar ambos `Rigidbody2D` dinámico y `CircleCollider2D` sólido (`isTrigger = false`), podían bloquearse físicamente en el pasillo `y=2..4` o en el vano de 1 casilla `(13,6)`. Se añadió `WorkerController.IgnoreStaffCollisions` (invocado en `EnsureNavigationPhysics` y `Start`) y `PlayerController.IgnoreWorkerCollisions` (invocado en `Awake` y `Start`) para ignorar colisiones físicas entre jugador y ayudantes activos. |
| 4 | **Ayudante sale de la cocina al comedor para llevar platos o limpiar mesas y vuelve** | OK | `WorkerController.DeliveryTaskRoutine` y `CleaningTaskRoutine` usan `WalkToTarget` / `WalkToRoutine` sin filtro de zona, cruzando `(13,6)` hacia `DeliveryCounter`, mesas del comedor y regresando a `idleGridPos` (`(16,4)`). |
| 5 | **Si el jugador coloca un mueble nuevo en la cocina el ayudante recalcula su ruta** | **Bug corregido** | `WorkerController.WalkToRoutine` ya recalculaba hasta 3 veces ante `!GridManager.Instance.IsWalkable(step.x, step.y)`, pero **`KitchenActor.WalkTo`** (usado cuando el ayudante va a estaciones de cocina o mostrador mediante `KitchenActor`) abortaba inmediatamente con `yield break` sin recalcular. Se añadió el ciclo de recálculo (`maxReplans = 3`) en `KitchenActor.WalkTo` y limpieza de `Speed = 0f` al abortar. |
| 6 | **Con la regla que impide a clientes entrar a la cocina, ayudante y jugador SÍ pueden pasar por `(13,6)`** | OK | `CustomerController.IsCustomerNavigableCell` solo se pasa como `cellFilter` en rutas de clientes; `WorkerController` y `KitchenActor` llaman `GridPathfinding.FindPath` sin filtro restrictivo y `(13,6)` permanece transitable (`isWalkable = true`, `IsCellFreeForCharacter = true`) para ayudante y jugador. |

---

## 2. Archivos Modificados y Creados

- [WorkerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Workers/WorkerController.cs): `IgnoreStaffCollisions` e `IgnoreAgainst` en `EnsureNavigationPhysics()` y `Start()` para ignorar colisiones `Physics2D` entre ayudantes y jugador/otros ayudantes.
- [PlayerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Characters/PlayerController.cs): `IgnoreWorkerCollisions()` en `Awake()` y `Start()` para evitar bloqueo mutuo con ayudantes activos independientemente del orden de inicialización.
- [KitchenActor.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/KitchenActor.cs): recálculo de ruta (`maxReplans = 3`) en `WalkTo(GridObject)` cuando una casilla intermedia deja de ser transitable tras colocar mobiliario nuevo.
- [RutasCocinaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RutasCocinaEditModeTests.cs): suite EditMode con `MockSaveManager`, limpieza previa de singletons con `DestroyImmediate` y `TearDown` en `try`/`finally` cubriendo los 6 criterios.

---

## 3. Verificación

- `python Reports/Dispatch/precompila.py`: ejecutado tras los últimos cambios con `0` errores en `Assembly-CSharp` y `Assembly-CSharp-Editor`.
