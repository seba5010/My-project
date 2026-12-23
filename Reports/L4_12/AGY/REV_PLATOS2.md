# Revisión — Persistencia platos-misión (L4_12, pasada 2)

**Alcance (solo lectura):** `SaveData.cs`, `DeliveryCounter.cs`, `KitchenActor.cs` (Cooking), `WorkerController.cs`, `QuestManager.cs`, `PlatosMisionPersistenciaEditModeTests.cs`, `FIX_PLATOS_MISION.md`, `REV_PLATOS.md`. No edité código, no ejecuté Unity, no usé git.

## Verificación del bug anterior

- **Resuelto (bug 1 de `REV_PLATOS.md`):** el vínculo ya no depende de referencias a `ActiveQuest`. Se guarda por `questID` (`SaveData.ReadyDishSaveEntry.linkedQuestIDs`, `SaveData.cs:64`), se restaura con `QuestManager.RestoreDishLinks/RegisterDish` resolviendo por ID contra misiones vigentes (`QuestManager.cs:1246-1284`), y la entrega consume el registro CWT antes de acreditar (`QuestManager.cs:1286-1295`). `RestorePendingQuestLinks` cubre ambos órdenes de carga (`DeliveryCounter.cs:192-197,241`, `QuestManager.cs:210-213`). La prueba nueva (`PlatosMisionPersistenciaEditModeTests.cs:117-157`) cubre recarga tras restore + doble entrega + consumo del vínculo.

## Hallazgos nuevos

### 1) [MEDIO] Un mismo plato puede acreditar varias misiones de la misma receta si estaban pendientes al cocinar
- **Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs:1273-1284`, `1302-1348`, `1246-1258`.
- **Escenario:** dos misiones activas/aceptadas `DescubrirRecetaExperimentando` con el mismo `targetID` y progreso 0 están pendientes al cocinar. `RecordCookedDish`/`RegisterDish` (savedIDs `null`) agrega ambos IDs al CWT; `HandleDishDelivered` pasa el set completo y `ApplyQuestProgress` suma progreso a todas las misiones elegibles del set en la misma entrega, completando dos misiones con un solo plato.
- **Arreglo (2 líneas):** al registrar un cocinado nuevo (`savedIDs == null`) vincular solo una misión pendiente por plato (o, al acreditar con `eligibleIDs != null`, salir tras acreditar la primera misión válida) y reflejar la misma regla en `GetLinkedQuestIDs`.

### 2) [MEDIO] `deferredLinks` no se limpia al retirar/descartar el plato antes de cargar misiones
- **Archivo:** `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:190-197`, `258-285`, `357-366`, `400-409`.
- **Escenario:** el mostrador restaura platos antes de que `QuestManager` esté cargado y guarda sus IDs en `deferredLinks`. Si ese plato se entrega, descarta (`DiscardDish`/`DiscardUnsafeDishes`) o se guarda en frío (`StorePreparedDish` -> `TakeSpecificDish`/`RemoveForPickup`) antes de que `RestorePendingQuestLinks` corra, la entrada queda colgada en `deferredLinks` (referencia fuerte al `DishInstance`) y puede re-registrarse al cargar misiones aunque el plato ya no esté en mostrador.
- **Arreglo (2 líneas):** eliminar el plato de `deferredLinks` en `RemoveForPickup` y en los caminos de descarte; opcionalmente ignorar en `RestorePendingQuestLinks` platos que ya no pertenezcan al mostrador.

## Pruebas

- No vi pruebas que afirmen algo falso; las existentes cubren save/load, reload tras restore, save viejo sin campo y misión inactiva/completada.
- **Falta cobertura:** caso de dos misiones de la misma receta activas al momento de cocinar (debe contar solo una por entrega/plato) y caso de descarte/almacenado/entrega mientras el vínculo sigue diferido (sin recarga de misiones todavía).

## Conclusión

**No está totalmente bien.** El bug de recarga por referencia quedó resuelto; quedan 2 bugs reales de consistencia (doble crédito multi-misión por un plato y limpieza de `deferredLinks`) y falta cobertura para esos escenarios. No ejecuté tests de Unity (solo revisión estática).
