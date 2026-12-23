# QA_ESTACIONES_COCINA — Auditoría del Ciclo de Estaciones de Cocina Inicial

**Fecha:** 2026-12-23  
**Alcance:** Scripts en `Assets/_Projet/Scripts/Cooking/`, `KitchenActor.cs`, `CraftingStation.cs`, `CraftingManager.cs`, `WashStation.cs`, `ColdStorageStation.cs`, `DeliveryCounter.cs`.  
**Restricciones respetadas:** Sin ejecución de Unity, sin comandos `git` destructivos ni `commit`/`push`, sin edición de `SaveData`, `Customers/`, `Workers/WorkerController.cs`, `MusicTasteTipPolicy.cs`, arte o escenas.

---

## 1. Estaciones y Subsistemas Revisados

1. **Estaciones de cocción directa (`CookingStation`):**
   - Cocina a gas (`stove_01` / `StationType.Cocina`)
   - Freidora (`StationType.Freidora`)
   - Parrilla (`grill_01` / `StationType.Parrilla`)
   - Horno industrial (`StationType.HornoIndustrial`)
2. **Estaciones de elaboración (`CraftingStation` + `ApplianceWorkstation`):**
   - Procesador (`CraftingStationType.Procesador`)
   - Molino (`CraftingStationType.Molino`)
   - Mesa de amasado (`CraftingStationType.MesaAmasado`, incluyendo preparaciones equivalentes de `MesaPreparacion`)
3. **Electrodomésticos sin backend `CraftingStation` (`ApplianceWorkstation`):**
   - Microondas (`MicrowaveStation`: descongelado rápido, descongelado de platos y recalentado)
   - Fregadero (`WashStation`: lavado de verduras/insumos)
   - Refrigerador (`ColdStorageStation` con `IsFreezer == false`: guardar/retirar insumos y platos)
   - Congelador (`ColdStorageStation` con `IsFreezer == true`: congelar/descongelar/guardar/retirar insumos y platos)
4. **Actores y despacho (`KitchenActor`, `DeliveryCounter`):**
   - Reservas exclusivas de preparación, recogida y limpieza entre jugador (Chef) y ayudante (`WorkerController`).
   - Cancelación/interrupción (`CancelTask`, `FinishTask`, `ReleaseTask`, `OnDisable`).
   - Persistencia y recarga (`PopulateAllStationsSaveData`, `RestoreStationState`, `ApplianceWorkstation.PopulateSaveData`, `ApplianceWorkstation.Restore`, `CraftingManager.PopulateSaveData`, `CraftingManager.RestoreStationFromSave`).
   - Regla 10 (`AGENTS.md`): verificación de halos/FX estrictamente detrás del mueble (`sortingOrder - 1`, `alpha <= 0.45f`).

---

## 2. Hallazgos y Bugs Detectados (y Correcciones Mínimas Aplicadas)

### Bug 1 — `ApplianceWorkstation.Restore()`: estación atascada en `DishReady` tras recarga con trabajo inválido
- **Archivo:** `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
- **Detalle:** Al restaurar `applianceJobs`, solo se validaba `pending.kind == ApplianceOperationKind.Craft`. Si un trabajo de `Wash`, `Freeze`, `Defrost` o `ReheatDish` referenciaba un `outputID` o `recipeID` inexistente (o `amount <= 0`), `Restore()` dejaba la estación en `Cooking` o `DishReady` sin poder completarse ni recogerse (`CollectIngredient` retornaba `false` y `TakeDish` retornaba `null` indefinidamente). Tampoco había guardia `state != StationState.Idle` al inicio de `Restore()`.
- **Corrección mínima:** Se agregó guardia `state != StationState.Idle` y validación de `pending.IsDish ? pending.dishRecipe == null : (pending.output == null || pending.amount <= 0)` para abortar limpiamente (`pending = null; return;`) si el recurso no existe.

### Bug 2 — `ApplianceWorkstation.CheckForActor()`: posible `NullReferenceException` en `RetrieveIngredient`
- **Archivo:** `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
- **Detalle:** En la rama `ApplianceOperationKind.RetrieveIngredient`, se accedía a `op.input.ingredientID` sin validar `op.input == null`.
- **Corrección mínima:** Se agregó `op.input == null ||` antes de consultar `PreservationManager.Instance.HasColdItem(...)`.

### Bug 3 — `ApplianceWorkstation.Commit()`: falta de guardia nula en `ThawDish`
- **Archivo:** `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
- **Detalle:** En la rama `ApplianceOperationKind.ThawDish`, se invocaba `PreservationManager.Instance.BeginThawPreparedDish(...)` sin comprobar `PreservationManager.Instance != null` en esa línea.
- **Corrección mínima:** Se agregó `PreservationManager.Instance != null &&` en la expresión.

### Bug 4 — `CookingStation.ReservePreparation()`: refuerzo de exclusividad de `TaskOwner`
- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
- **Detalle:** `ReservePreparation` dependía únicamente de `CanCook` (`currentState == StationState.Idle`) sin verificar explícitamente `TaskOwner != null`.
- **Corrección mínima:** Se agregó `TaskOwner != null` a la condición de rechazo de `ReservePreparation`.

---

## 3. Verificación por Aspecto del Ciclo

- **Colocar ingredientes y descuento único:**
  - `CookingStation.CommitCooking`: usa bandera `committing`, revalida stock antes de consumir y pasa inmediatamente a `StationState.Cooking` limpiando `TaskOwner`. Descuenta una sola vez.
  - `ApplianceWorkstation.Commit` / `CraftingStation.StartCraftingImmediate`: revalida antes de consumir; `CraftingStation` pasa a `CraftingState.Crafting` antes de guardar.
- **Temporizador, estado listo y quemado:**
  - `CookingStation`: `Update` y `AdvanceSuspendedTime` avanzan `currentCookTimer`, transicionan a `DishReady` y tras `GraceSeconds` (si `canSpoilOnStation`) pasan a `Burnt`, limpiables con `ReserveCleaning`/`FinishCleaning`.
  - `CraftingStation`: `TickCrafting` congela cuando `Time.timeScale <= 0`, pasa a `ReadyToCollect` y si `CanSpoil` tras `GraceSeconds` pasa a `Burnt`.
  - `ApplianceWorkstation` (sin `Craft`): `TickProduction` avanza hasta `DishReady`.
- **Retirar plato al inventario o mostrador:**
  - Insumos (`CollectPreparedIngredient` / `CollectIngredient`): atomicidad ante fallo/saturación usando `out int addedAmount` y bandera `completing` contra reentrada.
  - Platos (`TakeFinishedDish` / `TakeDish` -> `DeliveryCounter.DepositKitchenDish`): reserva de slot en mostrador antes de caminar y resguardo en `CarriedDish` si falla el depósito.
- **Cancelar o interrumpir:**
  - `KitchenActor.CancelTask()` -> `FinishTask()` -> `ReleaseTask(this)` devuelve `Preparing` a `Idle` (sin pérdida de ingredientes), libera `TaskOwner` en `DishReady` manteniendo el plato en la estación, y devuelve `Cleaning` a `Burnt`/`Idle`.
- **Dos actores (Jugador y Ayudante) en la misma estación:**
  - `ReservePreparation`, `Reserve`, `ReservePickup`, `ReserveCollection` y `ReserveCleaning` rechazan un segundo actor si la estación está ocupada o `TaskOwner != null`; `ReleaseTask` valida `TaskOwner == actor` para que la cancelación de un actor rechazado no libere la reserva del dueño legítimo.
- **Recarga de partida:**
  - `Preparing` no se persiste en `CookingStation` ni `ApplianceWorkstation`, evitando bloqueos tras recargar. `TaskOwner` inicia en `null` al instanciar/recargar.
- **Regla 10 (sin halos frontales):**
  - `CookingStation.EnsureCookingFX()`, `CraftingStation.EnsureActiveFXBehindStation()` y `MicrowaveStation.EnsureRunningFXBehindStation()` fuerzan `sortingOrder = stationRenderer.sortingOrder - 1` y `alpha <= 0.45f` (`0.35f`).

---

## 4. Pruebas EditMode Agregadas

- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/QaEstacionesCocinaEditModeTests.cs` (`[Category("QA_ESTACIONES_COCINA")]`)
- **Cobertura:**
  - `T01_CookingStations_FourFamilies_FullCycle_ConsumeOnce_Ready_Burnt_Clean`
  - `T02_CookingStation_CancelAndTwoActors_NoLostIngredients_ExclusiveOwnership`
  - `T03_CraftingStations_ProcesadorMolinoMesaAmasado_FullCycle_Ready_Burnt_Clean`
  - `T04_ApplianceWorkstation_TwoActors_And_Cancel_NoDuplicates`
  - `T05_ColdStorage_FridgeAndFreezer_StoreRetrieve_And_NullInputGuard`
  - `T06_MicrowaveStation_Defrost_And_ThawNullGuard`
  - `T07_ReloadSave_DoesNotLeaveStationsStuck_And_AbortsInvalidApplianceRestore`
  - `T08_Rule10_StationFX_NeverOccludeFront`
- **Estado de ejecución:** No ejecutadas (por directiva expresa de no ejecutar Unity en esta tarea).
