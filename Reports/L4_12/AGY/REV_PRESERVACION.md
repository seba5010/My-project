# Revisión — `PreservationManager` (cambio reciente de preservación)

**Tarea:** revisión de solo lectura (sin ejecutar Unity, sin editar código).  
**Cambio revisado:** `Assets/_Projet/Scripts/Managers/PreservationManager.cs` según `Reports/L4_12/AGY/FIX_PRESERVACION.md`.  
**Alcance verificado en código:** `PreservationManager.cs`, `SaveData.cs`, `InventoryManager.cs` y tests EditMode en `Assets/_Projet/Scripts/Core/Editor/` que referencian preservación.

## Resumen

- **No encontré** excepciones por modificar un diccionario durante `foreach`.
- **Sí encontré** un bug real de regresión funcional: el fix evita purgar el contador de un lote en frío, pero cuando se echa a perder una unidad ambiental del **mismo `itemID`**, el código resetea el contador compartido a `0` y lo conserva por seguir habiendo stock en frío; eso devuelve frescura gratis al lote refrigerado (reaparece el bug que el fix quería cerrar, en escenario de lote partido).
- **Sí hay una ventana real** (hasta el próximo tick de 5 s) donde un contador huérfano puede heredarse por una recompra/entrada rápida del mismo `itemID`, porque la poda solo ocurre en `TickAmbientSpoilage()`.
- **No encontré tests EditMode existentes rotos** por este cambio.

## Hallazgos

### 1) [BUG REAL] Lote frío recupera frescura al caducar un lote ambiental del mismo `itemID`

**Evidencia (`Assets/_Projet/Scripts/Managers/PreservationManager.cs`):**
- `TickAmbientSpoilage()` marca caducidad y **resetea** el contador compartido: `activePerishableTimers[spoilID] = 0f;` (línea 269), consume 1 unidad de inventario (líneas 270-279) y solo elimina el contador si `!IsPerishableStillTracked(spoilID)` (línea 282).
- `IsPerishableStillTracked()` considera "vivo" el id si existe en inventario **o** en `coldStorage` (líneas 765-769). Esto es lo que introdujo el fix para no purgar lotes fríos.
- `StoreInColdStorage()` ya no borra el contador al guardar (líneas 422-424) y `RetrieveFromColdStorage()`/`RetrieveColdItemForProduction()` conservan la antigüedad (líneas 449-450, 744).

**Escenario concreto:**
1. El jugador tiene 2 unidades de `ing_tomate` (perecedero, vida útil 300 s). El temporizador compartido llega a 280 s.
2. Guarda 1 unidad en frío (`StoreInColdStorage`, cantidad 1): queda 1 en inventario y 1 en `coldStorage`; el contador se conserva en 280 s (comportamiento nuevo, correcto).
3. Pasan ~20 s más a temperatura ambiente. `TickAmbientSpoilage()` incrementa el contador a `>= 300` y caduca 1 unidad del inventario (línea 271-279).
4. En esa misma caducidad ejecuta línea 269 (`timer = 0`) y, como `coldStorage` aún tiene 1 unidad del mismo `itemID`, `IsPerishableStillTracked()` devuelve `true` (línea 768), por lo que **no** elimina la entrada (línea 282).
5. Más tarde el jugador retira la unidad fría (`RetrieveFromColdStorage`). El contador no se reinicia porque ya existe (línea 450) pero quedó en `0` tras el paso 4: el tomate frío sale "fresco" y gana vida útil gratis.

**Impacto:** contradice el objetivo del fix ("la refrigeración no reinicia/otorga vida infinita"). No afecta a lotes fríos de un `itemID` que no tenga unidades ambientales caducando al mismo tiempo; sí afecta al caso de lote partido (parte en inventario, parte en frío), que es plausible en juego.

### 2) [BUG REAL / HUECO] Ventana de herencia de temporizador huérfano cuando el stock llega a 0 fuera del tick

**Evidencia:**
- La poda nueva solo se ejecuta al inicio de `TickAmbientSpoilage()` (`PruneDepletedPerishableTimers()`, línea 221) y al momento de caducar (línea 282). No se llama en `SyncToSave()`, `ResetForNewGame()` ni al cargar.
- `TickAmbientSpoilage()` corre cada `checkIntervalSeconds = 5f` (líneas 125-131).
- `InventoryManager.ConsumeIngredients/RemoveItem` (ver `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`, líneas 224-236, 256+) reducen inventario sin notificar a `PreservationManager`; tampoco lo hacen rutas de consumo por cocina/venta fuera del tick.

**Escenario concreto:**
1. Queda 1 `ing_leche` con temporizador 290/300 s.
2. El jugador la consume en cocina (stock del `itemID` queda en 0). No corre ningún tick en ese instante.
3. Dentro de los siguientes <5 s compra/recibe 1 `ing_leche` nueva.
4. Llega el tick: `PruneDepletedPerishableTimers()` ve que el id ahora sí está rastreado (volvió al inventario) y **no** lo poda; luego suma delta al temporizador viejo (290 + delta) y la leche nueva caduca casi de inmediato.

**Impacto:** es el mismo síntoma que el fix describe ("la siguiente compra hereda antigüedad"), pero en una ventana temporal pequeña. El fix mejora el caso común (poda en el siguiente tick), pero no cierra la carrera de "agotado -> re-adquirido antes del próximo tick".

### 3) [COMPORTAMIENTO / DISCREPANCIA] Cold storage pausa el deterioro; no lo "ralentiza"

**Evidencia:**
- `TickAmbientSpoilage()` solo itera `InventoryManager.Instance.GetAllItems()` (línea 223-224) y aplica multiplicadores de decaimiento sobre items en inventario (líneas 235-257).
- `StoreInColdStorage()` retira el item del inventario y lo mueve a `coldStorage` (líneas 404-420). Mientras está en `coldStorage` no pasa por `TickAmbientSpoilage()`, por lo que no se aplica ni `ambientSpoilageMultiplier` ni `refrigeratorDecayMultiplier`.
- `ApplyOfflineSpoilage()` también procesa solo inventario (`GetAllItems()`, línea 189-206) y solo items con `preservationState == PreservationState.Ambiente` (línea 193); no toca `coldStorage`.

**Escenario concreto:** guardar una unidad "refrigerada" (no congelada) con `asFrozen=false` la deja con temporizador congelado por completo mientras permanezca en `coldStorage`; no decae al 10% como sugiere el comentario de línea 422-423 ("La refrigeración solo ralentiza..." ).

**Nota:** la pausa total en cold storage es una limitación preexistente del sistema (antes del fix además se reiniciaba el contador al retirar, que era peor). El fix no la introduce, pero el comentario/texto del fix queda algo engañoso respecto al comportamiento real.

## Comportamiento al cargar / retirar del frío (lo pedido explícitamente)

- **Carga de save:** `LoadColdStorageFromSaveData()` reconstruye `coldStorage`, `storedDishes` y `activePerishableTimers` desde el save (líneas 140-175). Los timers cargados quedan en memoria aunque el stock ya no exista; se limpiarán en el primer `TickAmbientSpoilage()` (por la poda nueva). `ApplyOfflineSpoilage()` corre en `Start()` (línea 78) pero no usa timers ni cold storage, solo inventario ambiente y umbral de vida útil completa.
- **Retirar del frío:** con el fix se conserva la antigüedad (líneas 449-450, 744). Esto es correcto para evitar la vida infinita, pero implica que un item guardado muy cerca de expirar puede caducar rápido al volver a ambiente (en el siguiente tick de 5 s). **Eso es el comportamiento esperado del fix, no un bug de código**; puede percibirse como "caduca de golpe" comparado con el comportamiento anterior (buggy) que lo reseteaba a 0.
- **Saves antiguos:** si un save viejo guardó un item en frío sin timer (porque el código viejo lo borraba), al retirarlo el código nuevo inicializa a `0` solo si no hay contador (`ContainsKey`), por compatibilidad; no puede recuperar antigüedad que nunca se persistió. Migración aceptable.

## Lo que está bien (verificado)

- **Sin modificación de diccionario durante `foreach`:** `PruneDepletedPerishableTimers()` acumula claves en una lista y elimina después (líneas 780-790). `TickAmbientSpoilage()` itera la colección de inventario y luego aplica cambios sobre `activePerishableTimers` fuera de esa iteración (líneas 226-286). `ApplyOfflineSpoilage()` copia `GetAllItems()` a lista antes de iterar (línea 189).
- **Rutas de conversión de variante no tocadas por el fix:** `WashIngredient`/`FreezeIngredient`/`ThawIngredient`/`QuickDefrostInMicrowave`/`NotifyProductionOutput` siguen manejando sus propios timers por cambio de `itemID` (líneas 292-395, 693-753), coherente con lo declarado en el fix.
- **`ResetForNewGame()` limpia timers/cold/dishes** (líneas 112-119), evitando fuga entre sesiones.

## Tests EditMode revisados (sin romperse por este cambio)

Búsqueda en `Assets/_Projet/Scripts/Core/Editor/` por usos de `PreservationManager`/cold storage/timers:
- `PreparedDishPreservationEditModeTests.cs`: solo API estática de platos preparados (`EvaluatePreparedDishState`, `CanReheatPreparedDish`, constantes). No cubre timers de ingredientes.
- `DespachoPersistenciaEditModeTests.cs`: usa `StorePreparedDish`/estado de platos preparados; no usa timers de perecederos de ingredientes.
- `UiCocinaHudFixEditModeTests.cs`: prueba descarte de platos expirados en UI con `storedDishes`; no toca `activePerishableTimers`.
- `PapaTeOrdenesFixEditModeTests.cs`: llama `ThawIngredient`/`QuickDefrostInMicrowave` (rutas no modificadas por el fix).
- `WorkerAutonomyRuntimeQA.cs`: llama `StoreInColdStorage` y consulta `GetColdStorageItems()`, sin aserciones sobre reset/conservación de timer.
- `SaveDictionarySerializationTests.cs`: round-trip JSON de `perishableTrackers`/`coldStorageInventory` (formato intacto).
- `ServicioE2EPlayModeRunner.cs`, `P0PlayModeRuntimeUat.cs`, `WorkerTaskSafetyEditModeTests.cs`, `PendientesB2B7EditModeTests.cs`, `PlatosMisionPersistenciaEditModeTests.cs`: referencias de compilación/escenario, sin dependencia del comportamiento cambiado.

**Conclusión de tests:** no vi aserciones existentes que dependan de "guardar en frío reinicia timer" o "retirar reinicia timer". El riesgo real está en runtime (hallazgos 1 y 2), no en ruptura de estos EditMode tests.

## Recomendación mínima (para quien aplique el fix, no aplicada aquí)

- Al caducar una unidad en `TickAmbientSpoilage()`, antes de resetear a `0` para el resto del lote, considerar si queda stock en frío del mismo `itemID`: en ese caso conviene **no resetear** la antigüedad preservada (o separar contabilidad por ubicación). También conviene podar timers huérfanos al consumir/remover inventario o al menos en `SyncToSave()`/al detectar `stock == 0` en operaciones no-tick, para cerrar la ventana de 5 s.
- No cambié código (tarea de solo lectura). 
