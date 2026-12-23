# FIX_GUARDADO — Correcciones de persistencia (Guardar / Cargar)

**Fecha:** 2026-12-21  
**Alcance:** corrección de los hallazgos 2, 3, 5 y 6 de `Reports/L4_12/AGY/AUDIT_GUARDADO.md` y del hallazgo 7 (secciones 1 y 2) de `Reports/L1_04/codex_review8.log`. Sin ejecución de Unity ni comandos de shell (revisión estática).  
**Archivos excluidos respetados:** no se tocaron `DeliveryCounter.cs`, `KitchenActor.cs`, `CustomerController.cs`, `CookingStation.cs`, `QuestManager.cs` ni `SaveData.cs`.

---

## Resumen de cambios por hallazgo

### Hallazgo 2 — `CustomerManager`: restauración de comensales esperando sin congelar persistencia
- **`Assets/_Projet/Scripts/Managers/CustomerManager.cs:114-119, 129-193, 262-269`**:
  - Se añadió `hasStarted` (`CustomerManager.cs:114, 119`).
  - `PopulateWaitingDiners(Save.SaveData data)` (`CustomerManager.cs:129-152`): si `!restoredDiners` y `data.waitingDiners` está vacío o nulo (no había nada pendiente que restaurar), marca `restoredDiners = true` en lugar de congelar la persistencia para toda la sesión. Si había comensales pendientes por restaurar, protege la lista retornando sin sobrescribirla.
  - `RestoreWaitingDiners()` (`CustomerManager.cs:154-193`): espera hasta 30 frames si `BuildManager.Instance` o `SaveManager.ExistingInstance` aún no están listos. Si `build == null` y no había `waitingDiners` en el save, marca `restoredDiners = true` antes de salir.
  - `Update()` (`CustomerManager.cs:262-269`): si `hasStarted && !restoredDiners && !IsRestoringWaitingDiners` y `BuildManager.Instance != null && SaveManager.ExistingInstance != null`, reintenta `StartCoroutine(RestoreWaitingDiners())` para evitar bloqueo permanente tras una salida temprana o desactivación.

### Hallazgo 3 — `PreservationManager`: rehidratación en `OnLoadGame` y limpieza en nueva partida
- **`Assets/_Projet/Scripts/Managers/PreservationManager.cs:43, 58-120, 134-175`**:
  - Se suscribe a `SaveManager.OnLoadGame` en `OnEnable()` / `Start()` mediante `BindSaveManager()` (`PreservationManager.cs:58-91`) y se desuscribe en `OnDisable()` / `OnDestroy()` mediante `UnbindSaveManager()` (`PreservationManager.cs:63-72, 93-100`), usando `SaveManager.ExistingInstance` para no recrear el singleton al cerrar.
  - `HandleSaveLoaded(SaveData save)` (`PreservationManager.cs:102-106`) y `LoadColdStorageFromSaveData(SaveData save)` (`PreservationManager.cs:140-175`) rehidratan `coldStorage`, `storedDishes` y `activePerishableTimers` desde el save cargado y emiten `GameEvents.TriggerColdStorageUpdated()`.
  - Se añadió `ResetForNewGame()` (`PreservationManager.cs:112-119`) para limpiar `checkTimer`, `coldStorage`, `storedDishes` y `activePerishableTimers`.
- **`Assets/_Projet/Scripts/Save/SaveManager.cs:1243-1247`**:
  - En `CreateDefaultSave()` (invocado por `ResetSaveData()` y `StartNewGame()`), antes de `SaveGame()`, se invoca `PreservationManager.Instance.ResetForNewGame()` para evitar que `SyncToSave()` copie colecciones viejas al nuevo archivo de guardado.

### Hallazgo 5 — `EconomyManager`: rehidratación en `OnLoadGame` y restauración de reputación en nueva partida
- **`Assets/_Projet/Scripts/Economy/EconomyManager.cs:99, 173-233, 356-367`**:
  - Se suscribe a `SaveManager.OnLoadGame` en `OnEnable()` / `Start()` mediante `BindSaveManager()` (`EconomyManager.cs:173-205`) y se desuscribe en `OnDisable()` / `OnDestroy()` mediante `UnbindSaveManager()` (`EconomyManager.cs:178-187, 207-214`).
  - `HandleSaveLoaded(SaveData save)` / `LoadFromSaveData(SaveData save)` (`EconomyManager.cs:216-233`) rehidratan `coins` y `reputation` desde `SaveData`, reinician contadores contables en memoria (`ResetAccounting()`, `lastSpendSource`, `lastSpendAmount`) y disparan `OnCoinsChanged` y `OnReputationChanged`.
  - Se añadió `RestoreReputationSnapshot(int snapshotReputation)` (`EconomyManager.cs:356-367`) para restaurar reputación y limpiar contabilidad en memoria sin alterar firmas públicas existentes.
- **`Assets/_Projet/Scripts/Save/SaveManager.cs:1202-1206`**:
  - `StartNewGame()` ahora llama a `EconomyManager.Instance.RestoreReputationSnapshot(currentSaveData.reputation)` además de `RestoreCoinsSnapshot(currentSaveData.coins)`.

### Hallazgo 6 — `BuildManager`: evitar congelar la persistencia ante restauración abortada o parcial
- **`Assets/_Projet/Scripts/Building/BuildManager.cs:1605-1616, 1710-1716`**:
  - En `RestoreFromSave(SaveData data)`, cuando `data.hasSavedFurnitureLayout` es `true`, `snapshot.Count == 0` y `data.placedFurniture` era nulo o tenía entradas no resolubles (`BuildManager.cs:1605-1616`), en lugar de retornar en limbo con `furnitureLayoutInitialized = false` y `snapshotCaptureBlocked = true`, adopta el mobiliario de escena (`EnsureSceneFurnitureRegistered(true)`, `EnsureAllCountertopSupports()`, restauración de mesas y sockets, `RefreshKitchenJoins()`) y habilita `furnitureLayoutInitialized = true` y `snapshotCaptureBlocked = false`.
  - Al final de `RestoreFromSave` (`BuildManager.cs:1710-1716`), si `complete` es `false` por algún mueble que no pudo instanciarse, conserva `data.placedFurniture` sin sobrescribirlo pero desbloquea `snapshotCaptureBlocked = false` y `furnitureLayoutInitialized = true` para no congelar el guardado de la sesión.

### Hallazgo 7 (a) — Pérdida de mobiliario en traslado durante autoguardado o pausa
- **Verificado en código:** confirmado (no es falso positivo). Al iniciar el movimiento (`BuildManager.cs:742`), `movingObject.gameObject.SetActive(false)` desactiva el mueble, y `PopulateSaveData` (`BuildManager.cs:1475`) lo omitía por `!item.gameObject.activeInHierarchy`.
- **`Assets/_Projet/Scripts/Building/BuildManager.cs:1475`**:
  - `PopulateSaveData` incluye `movingObject` (`(!item.gameObject.activeInHierarchy && item != movingObject)`) conservando su última colocación confirmada (`gridPosition`, `rotationDegrees`, `instanceID`) si ocurre un autoguardado en primer plano.
- **`Assets/_Projet/Scripts/Save/SaveManager.cs:314-318`**:
  - En `OnApplicationPause(bool pauseStatus)` cuando `pauseStatus` es `true` (app a segundo plano), si `BuildManager.Instance.IsMovingExistingObject` es `true`, se invoca `buildMgr.CancelSelection()` antes de `SaveGame()`, devolviendo el mueble, soportes y sillas a su colocación confirmada antes de capturar.

### Hallazgo 7 (b) — Mesas en `TableState.Eating` sin comensal tras cargar
- **Verificado en código:** confirmado (no es falso positivo). `Table.RestoreServingFromEntry` (`Table.cs:1785-1789`) restaura `tableState = TableState.Eating` cuando hay platos servidos, mientras que `CustomerManager` solo restaura comensales esperando (`waitingDiners`). Como `Table.BlocksBuilding` (`Table.cs:756-759`) bloquea si `tableState != TableState.Available`, la mesa quedaba bloqueada permanentemente.
- **`Assets/_Projet/Scripts/Managers/CustomerManager.cs:233-260`**:
  - Al finalizar `RestoreDinersAtTables(BuildManager build, Save.SaveManager save)` (`CustomerManager.cs:233`), se invoca `ConvertOrphanedEatingTablesToDirty(build)` (`CustomerManager.cs:236-248`), que detecta mesas en `TableState.Eating` sin `currentCustomer`, sin `currentParty` y sin ningún `CustomerController` activo asignado (`HasActiveCustomerAtTable`, `CustomerManager.cs:250-260`), y llama a `table.MarkDirty()` para convertirlas en mesas sucias limpiables.
