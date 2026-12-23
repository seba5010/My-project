# Fix preservación lote frío / contador huérfano (L4_12)

**Alcance (solo archivos permitidos):**
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
- `Assets/_Projet/Scripts/Save/SaveData.cs` (solo campo nuevo opcional compatible con saves viejos)
- `Assets/_Projet/Scripts/Core/Editor/PreservacionLoteFrioEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/FIX_PRESERVACION2.md` (este reporte)

**No modificado:** `SaveManager`, `InventoryManager`, `GameEvents`, recetas, escenas, arte, QuestSO original, fórmulas de precios/tiempos, ni otros managers listados como prohibidos. No se ejecutó Unity. No se usó git.

## Hallazgo 1 (bug real) — lote frío recupera frescura al caducar unidad ambiental del mismo `itemID`

**Causa verificada:** `StoreInColdStorage()` conservaba el contador compartido en `activePerishableTimers`, pero no guardaba la antigüedad propia del lote frío. Cuando `TickAmbientSpoilage()` caducaba una unidad ambiental del mismo `itemID`, reseteaba `activePerishableTimers[itemID] = 0f` y lo mantenía porque `IsPerishableStillTracked()` devolvía `true` por el stock en frío. Al retirar (`RetrieveFromColdStorage()` / `RetrieveColdItemForProduction()`), si no existía contador se inicializaba a 0 o se mantenía el 0 reseteado, devolviendo el lote frío "fresco".

**Fix mínimo:**
- `SaveData.ColdStorageItemEntry` añade `float freshnessTimerSeconds` (opcional, default `0f`, compatible con saves viejos).
- `StoreInColdStorage()` captura la antigüedad actual antes de `RemoveItem` y la guarda en la entrada fría (máximo entre la edad capturada y la ya guardada al fusionar).
- `RetrieveFromColdStorage()` y `RetrieveColdItemForProduction()` restauran la antigüedad usando la regla pedida: si el contador actual es menor que la antigüedad guardada del lote frío, toman la mayor; si no hay contador, usan la edad guardada.

**Compatibilidad:** saves viejos sin `freshnessTimerSeconds` deserializan con `0f` (comportamiento de fallback equivalente al anterior solo en ese caso; no puede recuperarse antigüedad que nunca se persistió, como ya indicaba el reporte).

## Hallazgo 2 (bug real / hueco) — herencia de contador huérfano antes del siguiente tick

**Causa verificada:** la poda solo corría en `TickAmbientSpoilage()` (cada 5 s). Consumos/ventas/cocina reducían inventario fuera del tick sin notificar a `PreservationManager`; si el stock llegaba a 0 y entraba stock nuevo antes del tick, el contador viejo seguía en memoria.

**Fix mínimo:**
- `PreservationManager` se suscribe a `GameEvents.OnInventoryUpdated` (evento existente, sin tocar `InventoryManager`).
- Al recibir `newCount <= 0`, poda el contador de ese `itemID` solo si ya no está rastreado (`IsPerishableStillTracked()`), evitando borrar contadores cuando aún queda lote frío del mismo id (cuya antigüedad queda persistida en la entrada fría).
- Suscripción/desuscripción simétrica en `OnEnable`/`OnDisable`/`OnDestroy` para no filtrar handlers.

## No cambiado (intencional)

- Sin cambios en duraciones (`shelfLifeSeconds`), multiplicadores (`ambientSpoilageMultiplier`, `refrigeratorDecayMultiplier`, `frozenDecayMultiplier`), intervalos ni fórmulas.
- No se tocaron rutas de conversión de variante (`WashIngredient`/`FreezeIngredient`/`ThawIngredient`/`QuickDefrostInMicrowave`/`NotifyProductionOutput`) más allá del efecto seguro de la poda por evento al llegar stock a 0 (coherente con el objetivo).
- No se separó el contador compartido en un modelo nuevo por ubicación; se aplicó la regla mínima pedida (edad propia del lote frío + max al retirar).

## Tests

- Revisados por grep los usos de `PreservationManager` en `Assets/_Projet/Scripts/Core/Editor/` (incluye `PreparedDishPreservationEditModeTests`, `DespachoPersistenciaEditModeTests`, `UiCocinaHudFixEditModeTests`, `PapaTeOrdenesFixEditModeTests`, `WorkerAutonomyRuntimeQA`, `SaveDictionarySerializationTests`, etc.). No se modificaron.
- Añadido `PreservacionLoteFrioEditModeTests.cs` con cobertura de:
  - guardar en frío registra `freshnessTimerSeconds` en la entrada;
  - retirar del frío restaura la antigüedad guardada cuando el contador compartido fue reseteado a 0;
  - al retirar se toma la mayor entre contador actual y edad fría;
  - `RetrieveColdItemForProduction` también restaura antigüedad guardada;
  - stock que llega a 0 fuera del tick poda el contador huérfano inmediatamente (sin esperar tick), evitando herencia al reingresar stock;
  - con lote frío restante, la edad guardada del lote frío sobrevive y se restaura al retirar.

**Validación:** no se ejecutó Unity/EditMode tests en este entorno (prohibido por la tarea). Compilación no verificada en runtime de Unity aquí; cambios acotados a API existente + campo opcional serializable.
