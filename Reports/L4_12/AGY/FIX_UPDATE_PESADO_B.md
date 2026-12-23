# FIX_UPDATE_PESADO_B

## Alcance aplicado
Se aplicaron solo los puntos 2, 6, 10, 12 y 13 de `Reports/L4_12/AGY/AUDIT_UPDATE_PESADO.md`. No se tocaron otros archivos (ni `CustomerController`, `HUDController`, `PhoneUIController`, `CookStationUI`, `KitchenStationView`, `CookingStation`, `BuildUI`, `RecipeMasteryUI`, `MicrowaveStation`, ni assets/escenas/SaveData). No se ejecutó Unity ni comandos git.

## Cambios por archivo

### 1) `Assets/_Projet/Scripts/Building/KitchenPartitionGridSync.cs` (punto 2)
- `KitchenPartitionGridSync.cs:18-29`: se agregó caché de colliders de partición (`wallColliders`), scratch reusable (`previousOwnedScratch`) y bandera `dirty` para evitar el escaneo periódico.
- `KitchenPartitionGridSync.cs:31-45`: suscripción/desuscripción a eventos de construcción/expansión (`GameEvents.OnBuildModeToggled`, `GameEvents.OnExpansionUnlocked`) para refrescar solo cuando cambia la construcción/expansión.
- `KitchenPartitionGridSync.cs:47-87`: `Start`/`Update` ya no escanean cada 0.5 s de forma ciega; `Update` solo actúa cuando `dirty` está activo. Si `GridManager` aún no existe, reintenta con `refreshInterval` pero sin escaneo de colliders hasta tener grid.
- `KitchenPartitionGridSync.cs:89-112`: se agregó `ForceRefresh()` público para forzar refresco inmediato (compatibilidad con pruebas/refrescos explícitos) y handlers que marcan dirty.
- `KitchenPartitionGridSync.cs:129-179`: `RefreshWallCache()` escanea `BoxCollider2D[]` solo en refrescos explícitos/eventos y filtra muros `Wall_Kitchen_Partition_*` de la misma escena. `CollectWallCells()` estático se mantiene para `RegisterStaticPartition()` (ruta one-shot existente).
- `KitchenPartitionGridSync.cs:181-216`: `Synchronize()` usa la caché (`CollectWallCellsFromCache`) y reutiliza `previousOwnedScratch` con `Clear()+UnionWith()` en lugar de asignar un `HashSet` nuevo por sincronización.

**Comportamiento:** mismo resultado visual/lógico de bloqueo de celdas de partición; el escaneo pesado pasa a ser por evento/refresco forzado o inicialización, no cada 0.5 s.

### 2) `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs` (punto 6)
- `TableOrderNotesUI.cs:589-630` (`OrderedTableCache.GetTables`): en Play Mode ya no hace `Object.FindObjectsByType<Table>()` cuando cambia la lista activa; reconstruye la copia ordenada desde `Table.ActiveTables` (registro ya mantenido por `Table` lifecycle) solo cuando detecta cambio real. Se conserva el fallback de EditMode y el fallback array existente.

**Comportamiento:** las fichas y barras de paciencia se refrescan con el mismo tick de 0.4 s (`Update`/`RefreshNotes`, `TableOrderNotesUI.cs:98-106`), pero sin escaneo de escena por `FindObjectsByType<Table>()` en el camino normal de runtime.

### 3) `Assets/_Projet/Scripts/Input/CameraController2D.cs` (punto 10)
- `CameraController2D.cs:1-7,21-27`: se agregó `using VillaDelChef.Characters;` y throttle de búsqueda (`_nextPlayerSearchTime`, `PlayerSearchRetryInterval = 1f`).
- `CameraController2D.cs:168-179`: si `targetToFollow == null`, `Update()` reintenta como máximo 1 vez por segundo (`Time.unscaledTime`) antes de buscar jugador.
- `CameraController2D.cs:256-277`: `FindAndFollowPlayer()` intenta primero `PlayerController.Instance` (sin `Find`) y solo usa fallback por `FindWithTag`/`Find` si no hay instancia.

**Comportamiento:** misma recuperación de objetivo/cámara; elimina búsquedas globales por frame cuando no hay target.

### 4) `Assets/_Projet/Scripts/UI/MiracleHUDButton.cs` (punto 12)
- `MiracleHUDButton.cs:35-43`: se agregaron campos de caché de estado visual (`_lastDisplayMode/_lastSelectedId/_lastDisplaySecond/_lastIconSprite/_lastIconVisible`).
- `MiracleHUDButton.cs:92-112`: `ResolveSelectedMiracle()` mantiene semántica (equipado o primer desbloqueado) pero evita foreach anidados y reutiliza listas por índice.
- `MiracleHUDButton.cs:114-188`: `RefreshStateFromManager()` sigue siendo público y recalcula estado al llamarse, pero solo asigna texto/icono/color cuando cambia modo, milagro seleccionado, segundo entero o icono. Esto evita interpolar/crear strings en ticks de 0.25 s cuando el valor mostrado no cambió.

**Comportamiento:** mismos estados visible/activo/fatiga/recarga y mismo refresco inmediato al llamar `RefreshStateFromManager()` (compatible con `MiraclesEditModeTests`).

### 5) `Assets/_Projet/Scripts/UI/OrderBoardUI.cs` (punto 13)
- `OrderBoardUI.cs:611-629`: `RefreshAllWorkerCards()` solo escribe `workersCountText` si el texto cambió, evitando asignaciones/strings redundantes en el tick de 0.25 s.
- `OrderBoardUI.cs:652-661`: `GetAvailablePolicies()` cachea `Resources.LoadAll<WorkerPolicySO>("Policies")` (misma fuente) para no recargar/allocar en cada refresco de tarjeta.
- `OrderBoardUI.cs:684-766`: `WorkerCardUI.RefreshDisplay()` cachea nombre+política, estado, razón y política seleccionada; solo actualiza texto/estilo/dropdown cuando cambia el valor. Los indicadores de color se mantienen actualizados.

**Comportamiento:** mismo contenido de tarjetas de ayudantes y contador; menos asignaciones de strings/UI en refrescos periódicos mientras el tablero está abierto.

## Verificaciones realizadas (estáticas)
- Revisión directa de los 5 archivos modificados.
- `grep` de usos/firmas relevantes: `KitchenPartitionGridSync` (solo definición + `GridManager.Start()`), `FindAndFollowPlayer` (solo definición/llamadas internas de `CameraController2D`), `RefreshStateFromManager` (usado por `MiracleHUDButton`, `RestaurantBootstrap` y tests), `TableOrderNotesUI`/`OrderedTableCache`/`RefreshNotes` (usos en UI/tests existentes).
- Revisión de tests potencialmente sensibles: `MiraclesEditModeTests.cs` (llama `RefreshStateFromManager()` y espera cambios inmediatos), `TableOrderTakingEditModeTests.cs` / `QaComandasEditModeTests.cs` / `HUDRestosEditModeTests.cs` (usan `RefreshNotes`/EnsureInstalled), pruebas de cámara no llaman `FindAndFollowPlayer` ni dependen de retries por frame.
- No se ejecutaron tests/Unity por restricción de la tarea.

## Limitaciones / pendientes (fuera de alcance permitido)
- Punto 13 menciona "segundo entero por tarjeta"; el refresco de timer por tarjeta de pedido vive en `Assets/_Projet/Scripts/UI/OrderCardUI.cs` (`OrderCardUI.RefreshTimer()`), archivo no permitido para este agente.
- El punto 6 del audit sugiere también "mantener `Table.ActiveTables` sincronizado en `Table`"; no se tocó `Table.cs` por estar fuera de alcance. La nota en `Table.cs` ya indica sincronización por lifecycle y el cambio aplicado elimina el `FindObjectsByType` del camino de runtime en la UI.
- No se pudo validar compilación/runtime en Unity desde este entorno (la tarea lo prohíbe). Se recomienda correr pruebas EditMode relacionadas a milagros/comandas y smoke manual de cocina/puerta-partición/cámara/board.
