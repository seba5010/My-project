# FIX_DESPACHO · Villa del Chef

Revisión y corrección estática del 18 de diciembre de 2026 sobre
`QA_COCINA_ESTACIONES.md` (Bug 1, Bug 2 y Bug 4) y `REV_COHERENCIA.md` (prioridades 1 y 2).
No se ejecutó Unity, no se hizo git y no se tocaron escenas, `.meta`, `.asset` ni arte.

## Verificación previa: ¿Codex ya lo corrigió en FIX_GUARDADO?

**No.** `FIX_GUARDADO.md` documenta QG-01 a QG-14 (escena del save, afinidades,
migración sin versión, backup, `starterItemsGranted`, etc.), pero **no** la persistencia
térmica del mostrador ni el plato huérfano. `REV_COHERENCIA.md` (misma fecha) sigue
marcando QA_COCINA Bug 1 como **ABIERTO**, Bug 2 como **PARCIAL** y Bug 4 como **ABIERTO**,
y el código lo confirmaba antes de tocar nada:
`DeliveryCounter.cs:201-204` llamaba siempre a `ReheatDish()` al cargar. Se corrigieron los tres.

## Hallazgos intervenidos

| ID | Verificación | Cambio |
|---|---|---|
| Bug 1 (BLOQUEANTE) | Confirmado: `RestoreFromSave` llamaba `ReheatDish()` para todo plato con `heatLevel > 0.35`, y `ReheatDish()` incrementa `reheatCount` (`DishInstance.cs:216`). Tras 2 cargas el plato deja de ser servible y refrigerable. | Se persisten y restauran `preservationState`, `stateChangedTimestampSeconds` y `reheatCount` sin incrementar contadores. |
| Bug 4 (MENOR) | Confirmado: la edad del plato se reiniciaba en cada carga (`MarkFresh`/`ReheatDish` fijan timestamp). | `RestoreThermalState` conserva el timestamp guardado; un plato viejo sigue caducado tras cargar. |
| Bug 2 (GRAVE) | Confirmado: `StoreUnclaimedDishesForRecipe` omite platos reservados (`DeliveryCounter.cs:73`) y `ReleaseServingReservations` solo soltaba `isReserved`. | Al liberar una reserva cuyo pedido ya no existe, el plato se conserva en frío o se deja disponible en el mostrador, con aviso al jugador. |

## Archivos y líneas

### 1) Contrato de guardado (compatible con saves viejos)

- `Assets/_Projet/Scripts/Save/SaveData.cs:60-74` — `ReadyDishSaveEntry` extendido con
  `preservationState` (por defecto `Legacy`), `stateChangedTimestampSeconds` y `reheatCount`
  (líneas 71-73). Los saves antiguos no traen las claves: quedan en `Legacy/0/0` y cargan igual.
  El esquema `saveVersion` no cambia (`SaveData.cs:246`, v12 convive con `CURRENT_SAVE_VERSION = 16`
  de `SaveManager.cs:70-73`); JsonUtility ignora las claves ausentes.

### 2) Restauración idempotente

- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:250-284` — nuevo
  `RestoreThermalState(PreparedDishState state, float heat, int savedReheatCount, long savedStateTimestampSeconds)`:
  asigna el estado y el timestamp guardados (o `now` si el save es viejo), fija el tinte visual
  y apaga el vapor si corresponde. **No** llama a `ReheatDish()` ni incrementa `reheatCount`.
  Un `Legacy` con calor 1.0 migra a `Fresh` (no a `Reheated`).
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:207` — `RestoreFromSave` ahora llama
  `newDish.RestoreThermalState(entry.preservationState, entry.heatLevel, entry.reheatCount, entry.stateChangedTimestampSeconds)`
  en lugar de `FreezeDish()/ChillDish()/ReheatDish()`.

### 3) Captura en el guardado

- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:145-156` — platos del mostrador
  (campos térmicos en 152-154).
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:166-177` — platos llevados por ayudantes
  (campos térmicos en 173-175).
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:649-664` — `PopulateCarrySaveData` (campos
  térmicos en 661-662) para `kitchenCarriedDishes`, que el mostrador restaura junto a sus platos.

### 4) Plato huérfano al caducar la orden

- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:269-294` — `ReleaseServingReservations` evalúa
  el abandono **antes** de limpiar `isDeliveryReserved`/`isReserved`
  (`servingOrder != null && !isServed && !ServingOrderIsValid()`), identifica el plato huérfano
  (reservado en mostrador o llevado en mano hacia ese pedido) y lo deriva a recuperación.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:296-341` — `RecoverOrphanServingDish`:
  intenta `PreservationManager.StorePreparedDish(dish, false)`; si no se puede, devuelve el plato
  llevado al `DeliveryCounter` (`AddDish`) o lo deja sin reserva en el mostrador para otra orden.
  Avisa con `FloatingTextManager.ShowWarning` cuando no quedó en frío (el mensaje de éxito de
  conservación lo emite `StorePreparedDish`).

### 5) Regla R19 (SaveManager con miembros virtual)

No fue necesaria ninguna edición de `SaveManager.cs`: `CurrentSave`, `SaveData` y `MarkDirty`
ya son virtuales (`SaveManager.cs:79-80,89`). Los campos nuevos viven en `SaveData`, y
`NormalizeCollections` (`SaveManager.cs:864-921`) no requiere cambios porque las listas ya se
normalizan (`:871,:875`).

## Pruebas EditMode

`Assets/_Projet/Scripts/Core/Editor/DespachoPersistenciaEditModeTests.cs` (nuevo, 4 pruebas):

1. `TwoConsecutiveLoads_DoNotReheatOrResetAgeOfCounterDish` — simula dos cargas seguidas
   (restaurar → guardar → destruir mostrador → restaurar) y exige `reheatCount == 0`,
   estado `Fresh`, timestamp original y `CanBeStored`/`IsSafeToServe` vigentes.
2. `LoadedDish_KeepsOriginalAge_AndDoesNotRejuvenate` — Bug 4: un plato con edad mayor a
   `FreshServingWindowSeconds` sigue caducado tras cargar y no se ofrece a otra orden.
3. `LegacyEntryWithoutThermalFields_LoadsAsFreshWithoutReheatPenalty` — compatibilidad:
   una entrada vieja (sin campos térmicos) migra a `Fresh` sin penalización de recalentado.
4. `AbandonedServingReservation_LeavesReservedDishAvailableForAnotherOrder` — Bug 2: con el
   comensal ya en `Leaving`, `ReleaseServingReservations` libera la reserva y el plato vuelve a
   `FindMatchingDish` para otra orden.

Cada miembro usado en las pruebas fue verificado con grep contra su declaración
(`DeliveryCounter.RestoreFromSave/PopulateSaveData/AddDish/FindMatchingDish`, `Table.DinerOrderInfo`,
`CustomerController.currentState/assignedTable/orderedDish`, `PreservationManager.FreshServingWindowSeconds`,
campos privados `serving*` de `KitchenActor`).

## Validación y límites

- No se ejecutó Unity (indicación de la tarea) ni un compilador en este entorno: la validación es
  estática, releyendo cada línea editada y verificando por grep cada símbolo referenciado.
- Zonas prohibidas intactas (BuildManager, KitchenModuleJoin, KitchenFurniturePresentation,
  KitchenRunContinuity, KitchenLayoutPlan, GridObject, AssetDatabasePopulator, ChileEconomyPrices,
  Scripts/Backend, .asset/.meta/escenas/arte).
- Riesgo residual: el comportamiento en Play Mode (dos cargas reales desde disco, aviso al jugador
  en el mostrador) queda pendiente de la pasada EditMode/PlayMode en Unity.
