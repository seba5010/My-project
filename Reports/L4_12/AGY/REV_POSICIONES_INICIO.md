# Revisión Crítica — Posiciones de Inicio (REV_POSICIONES_INICIO)

Fecha: 2026-12-24
Ámbito: revisión de la implementación de Antigravity para `IsCellFreeForCharacter`, `TryFindNearestFreeCell`, `EnsureActorOnFreeCell` y sus usos en `RestaurantBootstrap` / `BuildManager`, más corrección de la prueba fallida `Customers_EntranceAndExitAreDoubleDoorsThreshold_AndNarrowPassageIsNavigable`.

Restricciones respetadas: no se ejecutó Unity, no se hicieron commits/push ni operaciones destructivas de Git, no se tocaron escenas/arte/SaveManager/SaveData/QuestSO ni fórmulas de guardado, precio o tiempo. Solo se modificaron los dos archivos permitidos y se creó este informe.

---

## 1. Resultado de la prueba fallida (`PosicionesInicioEditModeTests` línea 264)

**Conclusión: era un bug de la prueba, no del pathfinding A\*.**

- La prueba colocaba bloqueadores de mobiliario únicamente en `x = 14..18` sobre la fila `y = 12`, dejando libres `x = 8..13` y `x = 19..23`.
- La ruta devuelta por A\* (`(16,15) → (16,14) → (16,13) → (15,13) … (13,12) → … → (15,11)`) es una ruta legítima que rodea los bloqueadores por `x = 13`, no un fallo de A\*.
- `GridPathfinding` consulta `grid.IsWalkable`, y `GridObject.Setup → RegisterWithGrid → GridManager.SetOccupancy` marca correctamente como no transitables las celdas ocupadas por bloqueadores.
- **Corrección aplicada (test):** ampliar el bucle de bloqueadores a `for (int x = 8; x <= 23; x++)` de modo que la fila `y = 12` tape de muro a muro todo el interior (muros laterales en `x = 7` y `x = 24`; borde inferior `y = 0` bloqueado; la puerta superior es la entrada y no permite reingresar por debajo de la fila), dejando `(16,12)` como único paso. Al taponar `(16,12)` ya no existe ruta y `FindPath` retorna `null`.

---

## 2. Revisión crítica de la producción de Antigravity

Se verificaron las firmas y todos los llamadores en `Assets/_Projet/Scripts/**` (incluidos `Core/Editor`, `BuildManager`, `RestaurantBootstrap` y la propia suite de pruebas). No se cambió ninguna firma pública.

### 2.1 Bugs confirmados y corregidos

1. **`IsCellFreeForCharacter(requireInterior: true)` aceptaba la franja heredada de mercado como interior.**
   - `GridManager.InitializeGrid`/`ResolveDefaultZone` asigna `ZoneType.Market` a las filas `marketBounds = RectInt(0, 19, 32, 5)` (y = 19..23). En `02_Restaurant.unity` esa zona queda fuera del edificio, sobre el exterior negro (R37).
   - Consecuencia: `EnsureActorOnFreeCell`/BFS podían considerar “interior” una celda de esas filas y reubicar al jugador fuera del edificio (por ejemplo, jugador cerca del muro norte o bien origen acotado por `clamp` en y >= 19).
   - **Corrección:** cuando `requireInterior == true`, rechazar `cell.zone == ZoneType.Exterior` y también `cell.zone == ZoneType.Market && marketBounds.Contains(new Vector2Int(x, y))`. Se mantiene la validez de las celdas de la sala de expansión `exp_market` (x 26..31, y 0..15), que quedan fuera de `marketBounds`.

2. **`TryFindNearestFreeCell` tenía un segundo pase con `requireInterior: false`.**
   - Si el primer pase interior no encontraba celda, el fallback permitía devolver celdas `Exterior`, contradiciendo R37 y la semántica de `EnsureActorOnFreeCell` (solo usado en el interior del restaurante/restauración).
   - **Corrección:** eliminar el fallback; el método devuelve únicamente el resultado del pase `requireInterior: true`. El BFS sigue acotado por `maxIterations = gridWidth * gridHeight` y no usa bucles `while` sin cota.

3. **`IsCellFreeForCharacter` rechazaba toda celda con `occupyingObject != null` aunque fuera transitable.**
   - La transitabilidad ya está codificada en `cell.isWalkable` (los objetos bloqueantes ponen `isWalkable = false` vía `SetOccupancy`).
   - El chequeo redundante rechazaba celdas transitables con objeto no bloqueante, como puertas con `blocksWalkability = false`, provocando reubicaciones innecesarias al estar junto a/sobre ellas.
   - **Corrección:** eliminar `if (cell.occupyingObject != null) return false;`, conservando las comprobaciones de límites, `cells != null`, `cell != null`, `isUnlocked`, `isStaticObstacle` y `isWalkable`.

### 2.2 Falsos positivos verificados (sin cambios)

- **Bug de A\*:** falso positivo. `GridPathfinding` usa `IsWalkable`; el fallo de línea 264 provenía de los bloqueadores incompletos de la prueba (ver sección 1).
- **BFS por frame / rendimiento:** falso positivo. `EnsureActorOnFreeCell`/`TryFindNearestFreeCell` solo se invocan en inicialización (`RestaurantBootstrap.EnsurePlayerAvatarAndHelper`) y en restauración/movimiento a spawn inicial (`BuildManager.MovePlayerToStarterSpawn`, `EnsurePlayerOnFreeCellAfterRestore` dentro de `RestoreFromSave`). El BFS está acotado a 32×24 = 768 iteraciones.
- **`GridManager` sin inicializar:** falso positivo. `GridManager.Awake` ejecuta `InitializeGrid()` al añadirse el componente; `RestaurantBootstrap.EnsureCoreManagers` crea el `GridManager` antes de `EnsurePlayerAvatarAndHelper`, y los métodos tienen guardas `cells == null`. `BuildManager` espera un frame en su corrutina de inicialización antes de restaurar.
- **Posiciones iniciales ocupadas:** verificado en escena/código que la posición serializada del jugador `(-2.5,-8)` corresponde a celda libre `(13,4)`; el starter spawn `(-3.5,-8.5)` a `(12,3)`; el spawn de retorno por defecto `(0,3)` a `(16,15)`; y las puertas de entrada/salida de clientes a `(16,15)`.
- **Uso desde editores:** se revisaron los llamadores en `Scripts/Core/Editor/`; no dependen de un fallback exterior ni de la firma cambiada (no hubo cambio de firma). `BuildManager` no requirió cambios adicionales una vez corregido `GridManager`.

### 2.3 Observaciones pendientes (no modificadas por no ser bugs confirmados / evitar parches especulativos)

- **Colisionadores de media celda en electrodomésticos:** algunos colliders de cocina son más pequeños que la celda; podría existir solapamiento físico cerca de muebles aunque la celda esté libre. No se añadió una guarda especulativa basada en física para no introducir reubicaciones no verificadas.
- **Orden de `ExpansionManager.Start` vs `RestaurantBootstrap.Start` / `RestoreFromSave`:** la posición del jugador no se persiste dentro de `02_Restaurant` y `RestoreFromSave` se ejecuta tras el frame de espera de `BuildManager` (después de los `Start`), por lo que no se confirmó un fallo real.

---

## 3. Archivos modificados

1. `Assets/_Projet/Scripts/Core/Editor/PosicionesInicioEditModeTests.cs`
   - Línea 235: bucle de bloqueadores de `x = 14..18` a `x = 8..23` (fila completa muro a muro, único paso en `(16,12)`).
2. `Assets/_Projet/Scripts/Building/GridManager.cs`
   - `IsCellFreeForCharacter`: exclusión de la franja `Market` heredada cuando `requireInterior = true`; eliminación del rechazo redundante por `occupyingObject != null`; documentación XML actualizada.
   - `TryFindNearestFreeCell`: eliminado el fallback con `requireInterior: false`; solo búsqueda interior.

---

## 4. Estado de precompilación

No fue posible ejecutar `python Reports/Dispatch/precompila.py` desde esta sesión porque el entorno de herramientas disponible no expone un intérprete de shell/terminal (solo lectura/escritura/edición de archivos y búsquedas). Se realizó revisión manual de sintaxis, ámbitos y llamadores; el script queda pendiente de ejecución por el host:

```text
python Reports/Dispatch/precompila.py
```

Asimismo, la prueba `Customers_EntranceAndExitAreDoubleDoorsThreshold_AndNarrowPassageIsNavigable` queda pendiente de ejecución en Unity EditMode por el host (no se ejecutó Unity según las restricciones).
