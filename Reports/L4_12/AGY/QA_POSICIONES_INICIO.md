# Informe QA_POSICIONES_INICIO (`02_Restaurant`)

## 1. Alcance de la Auditoría
Se auditaron las posiciones de inicio, reubicación, navegación y reglas de aparición en `02_Restaurant` sobre:
- [RestaurantBootstrap.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs)
- [PlayerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Characters/PlayerController.cs)
- [GridManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Building/GridManager.cs)
- [BuildManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Building/BuildManager.cs)
- [KitchenPartitionGridSync.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Building/KitchenPartitionGridSync.cs)
- [WorkerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/WorkerManager.cs)
- [CustomerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/CustomerManager.cs)
- [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs)
- [GridPathfinding.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Utilities/GridPathfinding.cs)

No se ejecutó Unity, no se tocaron escenas, arte, `SaveManager.cs`, `SaveData.cs`, `QuestSO.cs`, recompensas ni fórmulas económicas.

---

## 2. Hallazgos por Requisito

### a) Posición inicial y recarga del Jugador (muros, muebles y celdas bloqueadas)
- **Bug confirmado**:
  1. `RestaurantBootstrap.EnsurePlayerAvatarAndHelper()` solo reubicaba al jugador a `(-2.5, -8.0, 0)` si `y < -11.0f || y > 28.0f || Mathf.Abs(y - (-6.2f)) < 0.2f`, sin verificar si la celda en `GridManager` correspondía a un muro, mueble, celda bloqueada o zona `Exterior`.
  2. `BuildManager.MovePlayerToStarterSpawn()` (en nueva partida) solo movía al jugador a `KitchenLayoutPlan.PlayerSpawnWorld` si ya se encontraba dentro de `kitchenBounds`, dejando sin validar posiciones en comedor, muros o exterior.
  3. `BuildManager.RestoreFromSave(SaveData)` restauraba muebles movidos por el jugador sin comprobar si el jugador había quedado sobre alguno de ellos.
- **Corrección mínima aplicada**:
  - En `GridManager.cs`: se añadieron `IsCellFreeForCharacter`, `TryFindNearestFreeCell` (BFS acotado a `gridWidth * gridHeight`, priorizando interior válido y con fallback general) y `EnsureActorOnFreeCell(Transform)` (actualiza `transform.position` y `Rigidbody2D.position`).
  - En `RestaurantBootstrap.cs`: `EnsurePlayerAvatarAndHelper()` llama a `GridManager.Instance.EnsureActorOnFreeCell(playerObj.transform)` cuando `!inCity && GridManager.Instance != null` antes de centrar la cámara.
  - En `BuildManager.cs`: `MovePlayerToStarterSpawn()` y todos los caminos de finalización de `RestoreFromSave(SaveData)` invocan `EnsureActorOnFreeCell` para garantizar que el jugador quede siempre en una celda libre y transitable.

### b) Entrada/salida de clientes en `Entrance_DoubleDoors` (R37) y anti-atasco
- **Verificado OK (sin cambios requeridos)**:
  - `CustomerManager.entranceGridPos` y `exitGridPos` apuntan a `(16, 15)` (umbral interior de `Entrance_DoubleDoors`, con migración en `Start()` desde coordenadas heredadas).
  - `GridPathfinding.FindPath` resuelve perímetros de objetos multicelda (`GetPerimeterWalkableNeighbors`) con movimiento cardinal en A* (`maxIterations = 1000`), por lo que pasos estrechados a 1 casilla por muebles siguen siendo navegables (y el collider de pies en `CustomerController.EnsureNavigationPhysics()` tiene radio `0.16f / scale`, compatible con pasos de 1 unidad).
  - Si no existe ruta hacia la mesa o hacia la salida, `CustomerLifecycleRoutine`, `PartySeatRoutine` y `WalkOut` liberan reservas atómicamente, ejecutan `FinishDeparture()` y despawnean al cliente sin bucles infinitos.

### c) Corredor central de cocina `y=2..4` y puerta `(13,5)`–`(13,6)` transitables para el ayudante (R15)
- **Verificado OK (sin cambios requeridos)**:
  - `GridManager.RegisterWallObstacles()` mantiene transitables `y=2..4` (`x=8..23`) y la puerta `(13,5)`–`(13,6)`–`(13,7)`.
  - `BuildManager.BlocksRestrictedPassage()` impide colocar mobiliario no-piso en el corredor `y=2..4` de cocina y en la puerta `(13, 5..7)`.
  - `KitchenPartitionGridSync` solo bloquea celdas cubiertas por colliders no-trigger `Wall_Kitchen_Partition_*`.
  - `WorkerManager.initialWorkerGrid` es `(16, 4)` (dentro del corredor central).

### d) Ayudante no aparece si no fue contratado (Sección 4.5)
- **Verificado OK (sin cambios requeridos)**:
  - `WorkerManager.ReconcileHelper(SaveData)` resuelve `data?.ResolveHelper()` y en `ApplyHelper` despawnea cualquier trabajador previo retornando inmediatamente si `helper == null`.
  - `WorkerManager.SpawnWorker` valida `data?.ResolveHelper()` antes de delegar a `ReconcileHelper`.
  - `RestaurantBootstrap.DisableRestaurantSceneDummyWorkers()` desactiva cualquier dummy legacy (`Worker_Tomas` / `Worker_Helper` fuera de `WorkerManager.activeWorkers`).

---

## 3. Pruebas Agregadas y Precompilación
- Archivo creado: [PosicionesInicioEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/PosicionesInicioEditModeTests.cs)
  - Usa `MockSaveManager` local sin modificar `SaveManager.cs`.
  - Sin `DontDestroyOnLoad` ni `while` sin límite.
  - Restaura todo estado estático en `TearDown` dentro de `try ... finally` y usa campos reales.
  - Cubre: reubicación desde muro/exterior, nueva partida sin solapamiento, carga con muebles movidos sobre la posición del jugador, entrada/salida `(16,15)` con paso estrecho y sin ruta, transitabilidad de corredor `y=2..4` y puerta `(13,5)-(13,6)`, y ausencia de ayudante cuando no está contratado.
- Validación de compilación: `python Reports/Dispatch/precompila.py` ejecutado tras la última edición.
