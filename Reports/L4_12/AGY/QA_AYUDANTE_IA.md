# QA_AYUDANTE_IA — Auditoría del Ayudante del Restaurante

**Fecha:** 2026-12-24  
**Alcance:** `WorkerController.cs`, `WorkerManager.cs`, `StaffMenuUI.cs`, `KitchenActor.cs` (y dependencias directas `SaveData_Chapters.cs`, `CustomerManager.cs`, `HelperIntroDialogUI.cs`, `KitchenLayoutPlan.cs`, `BuildManager.cs`, `DoorController.cs`) contra la **Sección 4.5** y la **Regla R19** de `AGENTS.md`.

---

## 1. Resultado de la Auditoría

| Criterio (Sección 4.5 / Regla R19) | Estado | Evidencia en Código |
| --- | --- | --- |
| Sin ayudante contratado no se instancia ningún NPC en la cocina | **CUMPLE** | `WorkerManager.ReconcileHelper` / `ApplyHelper` despacha cualquier worker activo y retorna sin instanciar si `SaveData.ResolveHelper()` es `null`. `WorkerManager.SpawnWorker` valida igualmente `ResolveHelper()` y `worker_{characterID}`. `RestaurantBootstrap.DisableRestaurantSceneDummyWorkers()` desactiva dummies legacy (`Worker_Tomas`, `Worker_Helper`). |
| El ayudante siempre es un personaje de Friends (nunca dummy ni el mono Tomás) | **CUMPLE** | `SaveData.ResolveHelper()` exige `CharacterSO.ResolveByID(selectedHelperCharacterID)` con `selectableAsHelper == true`, uniforme completo `ChefWhite` o `ChefBlack` y distinto del jugador. `HelperIntroDialogUI.GetEligibleHelperFriends()` y `TryHireHelper()` filtran exclusivamente desde `CharacterCatalog.GetIds(CharacterFilter.Helper)`. |
| El ayudante y el jugador salen del pool de clientes; al cambiar de ayudante el anterior vuelve a ser cliente | **CUMPLE** | `CustomerManager.GetExcludedDinerIdentities(SaveData)` excluye `selectedPlayerCharacterID` y `save.ResolveHelper()` (por `characterID` y `name`) en `GetEligibleFriendIds()` y `GetEligibleFriends()`. Al cambiar `selectedHelperCharacterID`, el ayudante anterior deja de estar en `excluded` de forma inmediata. |
| `ReleaseReservations` limpia `isCleaningReserved` e `isOrderTakingReserved` y llama `KitchenActor.CancelTask` | **CUMPLE** | `WorkerController.ReleaseReservations()` llama a `ReleaseTableReservation()` (limpia `isCleaningReserved` e `isOrderTakingReserved`, y restaura `TableState.Cleaning` a `TableState.Dirty`) y llama a `kitchenActor.CancelTask()` cuando `IsBusy`, `kitchenControlled` o `CarriedDish != null`, además de liberar `currentlyReservedDish` y `currentlyReservedDinerOrder`. |
| El ayudante no se queda atascado en el pasillo central de la cocina (filas `y = 2..4` libres) ni en la puerta de vaivén | **CUMPLE** | `KitchenLayoutPlan.Slots` no ocupa ninguna casilla en `y = 2..4` y deja libre `(13, 5)` frente a `KitchenDoorCell (13, 6)`. `BuildManager` configura las puertas (`KitchenModuleRules.IsDoor`) con `col.isTrigger = true` y `blocksWalkability = false`; `DoorController` abre por proximidad/trigger para `WorkerController`; `WorkerController.WalkToRoutine` usa `GridPathfinding.FindPath` con `MovementStuckTracker` y replanificación ante bloqueos. |
| Despedir o cambiar de ayudante a mitad de una tarea no deja estaciones ni mesas reservadas | **CUMPLE** | Tanto `StaffMenuUI.OnDismissHelperClicked()` como `HelperIntroDialogUI.TryHireHelper()` invocan `WorkerManager.ReconcileHelper()`, que ejecuta `DespawnWorker(worker)` sobre el ayudante saliente llamando a `worker.ReleaseReservations()` antes de desactivar y destruir su `GameObject`. `KitchenActor.CancelTask()` -> `FinishTask()` libera `CookingStation.ReleaseTask`, `ApplianceWorkstation.ReleaseTask`, `DeliveryCounter.ReleaseKitchenSlot` y `ReleaseServingReservations()`. |
| Al guardar y recargar se conserva el mismo ayudante | **CUMPLE** | `SaveData` persiste `selectedHelperCharacterID` y `helperChefOutfit`. `WorkerManager.OnLoadGame(SaveData)` libera reservas previas de sesión y ejecuta `ReconcileHelper(data)`, reconstruyendo el mismo ayudante con su uniforme y política guardada. |

**Bugs reales encontrados en código de producción:** 0 (no se modificaron archivos de producción, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas ni fórmulas).

---

## 2. Pruebas EditMode Agregadas

Archivo creado: [`Assets/_Projet/Scripts/Core/Editor/AyudanteIaEditModeTests.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/AyudanteIaEditModeTests.cs)

- Mock `MemorySave : SaveManager` con `override CurrentSave`, `override SaveData` y `override MarkDirty()` (Regla R19).
- Limpieza de singletons previos mediante `DestroyImmediate` antes de `Awake()` en `SetUp`.
- `[TearDown]` protegido con bloques `try / finally` para reconciliar, destruir todos los objetos/assets creados y restaurar campos estáticos.
- Casos implementados:
  1. `SinAyudanteContratado_NoSeInstanciaNingunNpcEnCocina`
  2. `AyudanteSiempreEsFriend_NuncaDummyNiMonoTomas`
  3. `AyudanteYJugadorSalenDelPoolDeClientes_YAlCambiarAyudanteElAnteriorVuelveASerCliente`
  4. `ReleaseReservations_LimpiaCleaningYOrderTaking_YLlamaKitchenActorCancelTask`
  5. `PasilloCentralFilas2A4_YPuertaDeVaiven_EstanLibresYTransitables`
  6. `DespedirOCambiarAyudanteAMitadDeTarea_NoDejaEstacionesNiMesasReservadas`
  7. `GuardarYRecargar_ConservaElMismoAyudante`

---

## 3. Verificación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (168 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```
