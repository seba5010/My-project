# QA_LIMPIEZA_MESAS — Auditoría del Ciclo de Mesas Sucias del Comedor

**Fecha**: 2026-12-24  
**Alcance**: `Table.cs`, `WorkerController.cs`, `PlayerController.cs`, `CustomerManager.cs` (y flujo asociado en `CustomerController.cs`, `CustomerPartyController.cs`, `WorkerManager.cs`, `TouchInputManager.cs`).  
**Restricciones respetadas**: Sin ejecución de Unity, sin comandos `git`, sin tocar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas, tiempos ni fórmulas de economía.

---

## 1. Resultados de la Auditoría por Criterio

1. **Al irse un cliente la mesa queda sucia y no recibe clientes nuevos hasta limpiarse** — **OK**
   - `CustomerController.BeginDeparture()` marca `hadEaten = true` en `Paying` / `Eating` y `ReleaseSeatAndMeal(hadEaten)` invoca `assignedTable.MarkDirty()` (o `CustomerPartyController.ReleaseReservation()` al terminar el grupo).
   - `Table.MarkDirty()` fija `tableState = TableState.Dirty`, `needsCleaning = true` y libera sillas.
   - `Table.HasAvailableChair()` y `Table.CanAccommodateParty(...)` retornan `false` mientras `needsCleaning || isCleaningReserved || tableState != TableState.Available`.

2. **Jugador la limpia tocándola y el ayudante la limpia solo, sin limpiarla ambos a la vez ni contar/cobrar doble** — **OK**
   - `PlayerController.TryInteractWithNearby()` / `TouchInputManager` invocan `Table.Interact()`.
   - `Table.Interact()` bloquea la limpieza manual si `tableState == TableState.Cleaning` (cuando el ayudante ya está limpiando).
   - Si el jugador limpia mientras el ayudante apenas caminaba (`TableState.Dirty`, `isCleaningReserved = true`), `Table.FinishCleaning()` deja `tableState = TableState.Available`, `needsCleaning = false`, `isCleaningReserved = false`. `WorkerController.CleaningTaskRoutine` valida `targetTable.isCleaningReserved && (targetTable.needsCleaning || targetTable.tableState == TableState.Dirty)` tanto en `WalkToTarget` como al llegar, abortando sin ejecutar `StartCleaning()` ni `FinishCleaning()` doble.
   - Dos ayudantes tampoco compiten: `WorkerController.FindDirtyTable()` filtra `!table.isCleaningReserved && table.tableState != TableState.Cleaning`.

3. **Si el ayudante es despedido a mitad de limpieza la mesa no queda reservada para siempre** — **OK**
   - `WorkerManager.DespawnWorker(worker)` (y `WorkerController.OnDisable` / `OnDestroy`) invocan `worker.ReleaseReservations()`, que detiene/dispone `activeTaskRoutine` y llama a `ReleaseTableReservation()`.
   - `ReleaseTableReservation()` restaura `currentlyReservedTable.tableState = TableState.Dirty` si estaba en `TableState.Cleaning` con `isCleaningReserved`, y limpia `isCleaningReserved = false` y `currentlyReservedTable = null`.

4. **Una mesa de grupo (2x2 o más) se limpia entera y todas sus sillas quedan libres** — **CORREGIDO (bug menor confirmado)**
   - **Hallazgo**: `Table.FinishCleaning()` limpiaba `placedDishes`, `servedDish`, `surfaceSlots` y `paneraVisual`, pero no iteraba `chairs` para asegurar `chair.SetOccupied(false)` si alguna silla había quedado ocupada fuera de `MarkDirty()` (p. ej. tras `RestoreServingFromEntry` o estado parcial de grupo).
   - **Corrección**: En `Assets/_Projet/Scripts/Restaurant/Table.cs` (`FinishCleaning`), se agregó el bucle `foreach (var chair in chairs) { if (chair != null) chair.SetOccupied(false); }` antes de `ClearPlayerFocus()`.

5. **Guardar y recargar con mesas sucias las mantiene sucias** — **OK**
   - `Table.PopulateAllTablesSaveData(SaveData)` persiste `isDirty = (needsCleaning || tableState == TableState.Dirty || tableState == TableState.Cleaning)` y los slots `EmptyDirty`.
   - `Table.RestoreAllTablesFromSave(SaveData)` / `TryRestoreServingFromSaveManager()` invocan `RestoreServingFromEntry`, que restaura `needsCleaning = true`, `tableState = TableState.Dirty`, `isCleaningReserved = false` y el indicador visual correspondiente.

6. **Con todas las mesas sucias y sin ayudante los clientes esperan o se van sin quedar trabados en la puerta** — **OK**
   - `CustomerManager.SpawnLoop()` y `CanAdmitCustomers(...)` consultan `HasAvailableTables()` / `HasAvailableTableForParty(...)`, evitando generar nuevos clientes mientras todas las mesas están sucias.
   - Si un cliente ya estaba en puerta (`CustomerLifecycleRoutine` o `PartyLifecycleRoutine`) y `FindAvailableTable()` / `FindTableForParty()` devuelve `null`, ejecuta `LeaveRestaurantRoutine()` -> `WalkOut()` -> `FinishDeparture()` -> `DespawnCustomer()` (o `DisbandPartyAndLeave()`), sin quedar bloqueado en la puerta.

7. **El aviso visual de mesa sucia aparece y desaparece correctamente** — **OK**
   - `Table.MarkDirty()` activa `dirtyIndicator` (creando `DirtyVisual` vía `CreateDefaultDirtyVisual()` si no hay vajilla Sims activa en `surfaceSlots`).
   - `Table.FinishCleaning()` desactiva `dirtyIndicator` (`dirtyIndicator.SetActive(false)`), limpia `surfaceSlots` y oculta `placeSettingVisual` / `paneraVisual`. `InteractionPrompt` refleja `"Mesa Sucia (toca para limpiar)"` vs `"Mesa del Restaurante"`.

---

## 2. Archivos Modificados y Creados

- **Modificado**: `Assets/_Projet/Scripts/Restaurant/Table.cs` — liberación explícita de todas las sillas en `FinishCleaning()`.
- **Creado**: `Assets/_Projet/Scripts/Core/Editor/LimpiezaMesasEditModeTests.cs` — 7 pruebas EditMode (`[Category("QA_LIMPIEZA_MESAS")]`) con `MockSaveManager`, limpieza de singletons previos con `DestroyImmediate`, `LogAssert.Expect` para `Destroy` en EditMode y `TearDown` con `try/finally`.
- **Creado**: `Reports/L4_12/AGY/QA_LIMPIEZA_MESAS.md` — este informe.

---

## 3. Verificación de Compilación (`precompila.py`)

Comando ejecutado tras la última edición:

```text
python Reports/Dispatch/precompila.py
```

Resultado observado:
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (175 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`

*(Nota: Unity no fue ejecutado por restricción de la tarea; las pruebas EditMode quedan listas y compilando sin errores para su ejecución en Unity Test Runner).*
