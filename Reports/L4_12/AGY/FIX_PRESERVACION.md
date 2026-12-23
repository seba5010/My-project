# Fix de preservación de perecederos — PreservationManager

**Origen:** `Reports/L4_12/PENDIENTES_LANZAMIENTO.md` sección B (AUDIT_COCINA H-08).
**Único archivo editado:** `Assets/_Projet/Scripts/Managers/PreservationManager.cs`.
**Alcance:** sin ejecutar Unity (se corre después), sin cambios en duraciones, en `SaveData` ni en el formato del save.

## Resumen

Se corrigieron los dos defectos de contabilidad de antigüedad de perecederos:

1. **Contador huérfano al agotarse un lote** (`TickAmbientSpoilage`, antigua línea 220-256 y persistencia 779-784): al llegar el stock a cero el contador por `itemID` quedaba vivo en `activePerishableTimers` y se serializaba en `perishableTrackers`. La siguiente compra del mismo id heredaba esa antigüedad y podía echarse a perder antes de tiempo.
2. **Vida infinita por refrigeración** (`StoreInColdStorage` 391-417, `RetrieveFromColdStorage` y `RetrieveColdItemForProduction` 732-737): guardar en frío borraba el contador y retirar lo reiniciaba a cero, de modo que almacenar y sacar el mismo lote prolongaba su vida indefinidamente.

## Cambios aplicados

### (a) Limpieza del contador cuando el stock llega a cero

- Nuevos helpers privados:
  - `IsPerishableStillTracked(string itemID)`: el id sigue vivo si hay unidades en inventario **o** en `coldStorage` (`amount > 0`).
  - `PruneDepletedPerishableTimers()`: recorre `activePerishableTimers`, recoge los ids no rastreados y los elimina después del recorrido (sin mutar el diccionario durante el `foreach`).
- `TickAmbientSpoilage` llama a `PruneDepletedPerishableTimers()` al inicio de cada tick (cubre consumos por cocina, ventas u otras rutas que dejaron stock en cero).
- En el bucle de caducidad, tras descomponer una unidad se verifica `IsPerishableStillTracked(spoilID)`; si el lote quedó agotado se elimina su entrada del diccionario en lugar de dejarla en `0`.

Los lotes conservados en frío **no** se purgan: se mantiene su contador mientras existan en `coldStorage`.

### (b) La refrigeración solo ralentiza, no reinicia

- `StoreInColdStorage`: se eliminó `activePerishableTimers.Remove(itemID)`; el contador acumulado se conserva al guardar.
- `RetrieveFromColdStorage`: se eliminó el reinicio `activePerishableTimers[itemID] = 0f`; solo se inicializa a `0` si el id no tenía contador previo.
- `RetrieveColdItemForProduction`: misma regla (`if (!activePerishableTimers.ContainsKey(id)) ... = 0`), sin reiniciar la antigüedad al sacar para producción.

## No modificado (fuera de alcance)

- Duraciones y constantes (`FreshServingWindowSeconds`, `ChilledLifetimeSeconds`, `FrozenLifetimeSeconds`, etc.).
- `SaveData` / `PerishableTrackerEntry` y el formato JSON de `perishableTrackers`.
- Conversiones de variante que sí cambian de id (`WashIngredient`, `FreezeIngredient`, `ThawIngredient`, `QuickDefrostInMicrowave`, `NotifyProductionOutput`): siguen inicializando el contador del **nuevo** id, por tratarse de un ítem distinto. Si se quisiera heredar antigüedad entre variantes sería otro cambio de diseño.
- `ApplyOfflineSpoilage`: no usa `activePerishableTimers`; sin cambios.
- El punto 3 de la sección B (qué significa congelar platos / pausa) no formaba parte de esta tarea.

## Verificación

- Revisión por grep de los usos en `Assets/_Projet/Scripts/Core/Editor/`:
  - `PreparedDishPreservationEditModeTests`, `DespachoPersistenciaEditModeTests`, `UiCocinaHudFixEditModeTests`, `PapaTeOrdenesFixEditModeTests`, `WorkerTaskSafetyEditModeTests`, `WorkerAutonomyRuntimeQA` (usa `StoreInColdStorage`/`GetColdStorageItems`, sin aserciones sobre el reinicio de contadores), `SaveDictionarySerializationTests` (round-trip de `perishableTrackers`, formato intacto), `ServicioE2EPlayModeRunner`, `P0PlayModeRuntimeUat`.
  - Ninguna prueba depende de que guardar/retirar reinicie el contador, por lo que no se rompe ninguna expectativa.
- Sin errores de sintaxis C#: los helpers usan `List<string>` y lambdas ya disponibles en el archivo; el diccionario no se muta durante su `foreach`.

## Pendiente de verificación en Unity

Compilar y correr las suites de `PreservationManager` / despacho en el editor (no ejecutado por instrucción). Escenario manual sugerido: comprar un perecedero, cocinarlo hasta agotar el stock, volver a comprar el mismo id y confirmar que arranca fresco; guardar en refrigerador, esperar, retirar y confirmar que conserva la antigüedad previa.
