# Revisión — Persistencia platos-misión (L4_12)

**Alcance (solo lectura):** `SaveData.cs`, `DeliveryCounter.cs`, `KitchenActor.cs` (Cooking), `WorkerController.cs`, `QuestManager.cs`, `PlatosMisionPersistenciaEditModeTests.cs`, `FIX_PLATOS_MISION.md`. No edité código, no ejecuté Unity, no usé git.

## Hallazgos

### 1) [ALTO] Reload de misiones invalida los vínculos ya restaurados (crédito perdido + vínculo se borra al guardar)
- **Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs:111-112`, `1245-1277`, `1279-1287`, `1295-1311`, `1092-1214`, `196-213`.
- **Escenario:** se carga una partida y un plato en mostrador queda vinculado (`pendingDeliveries` guarda refs de `ActiveQuest`). Luego ocurre `ReloadQuestsFromSave()`/`OnLoadGame` (o segunda carga): `LoadQuests()` reconstruye `activeQuests` con nuevas instancias. `GetLinkedQuestIDs` descarta las refs viejas (`!activeQuests.Contains(q)`) y `ApplyQuestProgress` no acredita (`!eligible.Contains(q)` por referencia) → la entrega no suma y el siguiente guardado pierde `linkedQuestIDs`.
- **Arreglo (2 líneas):** guardar IDs de misión en vez de refs (`ConditionalWeakTable<DishInstance, List<string/*questID*/>>`); al entregar/guardar resolver por `questID` contra `activeQuests` actual (no por referencia de `ActiveQuest`).

### 2) [MEDIO] No hay prueba para el caso de recarga posterior al restore (el bug 1 queda fuera)
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/PlatosMisionPersistenciaEditModeTests.cs:74-117`.
- **Escenario:** los tests cubren carga inicial (ambos órdenes mostrador/quests) y save viejo sin campo, pero nunca llaman `ReloadQuestsFromSave()`/simulan `OnLoadGame` después de restaurar el plato; por eso no detectan la invalidación de vínculos.
- **Arreglo (2 líneas):** agregar un caso que, tras `RestoreFromSave`+`ReloadQuestsFromSave()`, entregue y espere progreso=1 y que `PopulateSaveData` siga exportando el `linkedQuestID`.

## Lo que sí se ve bien
- Save viejo sin `linkedQuestIDs`: `JsonUtility` lo deja `null` y el código lo trata como “sin crédito retroactivo” (`DeliveryCounter.RestoreFromSave:226-227`, `QuestManager.RestoreDishLinks/RegisterDish:1258-1277`); el test de línea 117 lo cubre.
- No doble conteo por misma entrega: `HandleDishDelivered` quita la entrada (`pendingDeliveries.Remove`) y `ApplyQuestProgress` solo acredita con elegible, progreso 0 y clamp a requerido (`QuestManager:1279-1337`).
- Misiones no aceptadas/completadas: se filtran al exportar/restaurar y el test 132 confirma que no se acredita tras reactivar.
- Platos descartados/expirados/vendidos por flujo normal: no dejan fuga fuerte porque el vínculo vive en `ConditionalWeakTable` (se libera con el plato); `PopulateSaveData` solo serializa platos presentes.
- Carried dishes se serializan con dedupe (`KitchenActor:773-813`) y se reinyectan al mostrador al restaurar (`DeliveryCounter:206-215`).

## Conclusión
**No está totalmente bien.** Hay 1 bug real de recarga (bug 1) que puede hacer perder el crédito/link del plato en escenarios de reload/load; el resto revisado cumple lo pedido. No ejecuté tests de Unity (solo revisión estática).