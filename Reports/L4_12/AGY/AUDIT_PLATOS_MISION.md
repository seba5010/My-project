# AUDIT_PLATOS_MISION — Bug: platos de misión (Descubrir/Cook) pierden el vínculo tras guardar/salir/recargar

**Proyecto:** Villa del Chef  
**Área:** Persistencia (SaveData) + Misiones (QuestManager) + Cocina/Entrega  
**Estado:** Hallazgo confirmado estáticamente (no se ejecutó Unity; solo lectura de código)  
**Ruta del save:** `Application.persistentDataPath/villadelchef_save.json` (SaveManager.cs:74)  
**Versión de save actual:** `CURRENT_SAVE_VERSION = 16` (SaveManager.cs:72)

---

## 1. Dato exacto que no se guarda ni se restaura

El **vínculo plato → misión activa** (`questID` / `linkedQuestID` de la misión `DescubrirRecetaExperimentando` asociada a un `DishInstance` concreto).

- `DishInstance` (Assets/_Projet/Scripts/Cooking/DishInstance.cs:8-339) **no tiene campo** `questID`, `missionID`, `linkedQuestID` ni equivalente que asocie el plato con una misión. Sus únicos campos de objetivo son `targetCustomer`, `targetTable`, `targetDinerOrder`, `isReserved` (líneas 17-20), marcados `[System.NonSerialized]` → no persisten.
- `QuestManager.pendingDeliveries` (Assets/_Projet/Scripts/Managers/QuestManager.cs:111-112) es una `ConditionalWeakTable<DishInstance, List<ActiveQuest>>` **pura en RAM**. No se serializa; al guardar/salir y recargar se pierde por completo.
- `SaveData.ReadyDishSaveEntry` (Assets/_Projet/Scripts/Save/SaveData.cs:61-74) serializa `recipeID`, `appliedDressingID`, `dressingTipBonus`, `heatLevel`, `slotIndex`, `kitchenMasteryCredited`, `preservationState`, `stateChangedTimestampSeconds`, `reheatCount`. **NO tiene campo `questID`/`linkedQuestID`**.
- Listas de SaveData que usan `ReadyDishSaveEntry`: `deliveryCounterDishes` (SaveData.cs:341), `kitchenCarriedDishes` (SaveData.cs:342). Ninguna otra entrada de save lleva `questID` de plato.

**Dato faltante:** `string linkedQuestID` (o `questID`) opcional, null-safe, en `ReadyDishSaveEntry` (y opcionalmente cacheado en `DishInstance`), con migración para saves viejos y rehidratación de `pendingDeliveries` al cargar.

---

## 2. Cómo se asigna el vínculo en sesiíón (y por qué muere en la recarga)

Flujo en una sola sesión (sin guardar):

1. `CookingStation.CollectFinishedDish()` (CookingStation.cs:371) llama `QuestManager.Instance.RecordCookedDish(finishedDish)` después de `finishedDish.Setup(recipe)` (CookingStation.cs:388-400).
2. `QuestManager.RecordCookedDish(DishInstance dish)` (QuestManager.cs:1236-1248): para cada quest activa de tipo `DescubrirRecetaExperimentando` cuyo `targetID` coincida con `dish.recipeData.recipeID` y que aún no tenga progreso, hace `pendingDeliveries.GetOrCreateValue(dish).Add(q)`. **Aquí nace el vínculo plato→misión, solo en RAM.**
3. `QuestManager.HandleDishDelivered(object instance, object table)` (QuestManager.cs:1250-1259): al entregar, busca el plato en `pendingDeliveries`; si no está, **no avanza progreso** y sale temprano. Si está, lo retira y llama `ApplyQuestProgress(QuestType.DescubrirRecetaExperimentando, dish.recipeData.recipeID, 1, eligible)`.

Flujo tras guardar/salir/volver:

4. Guardado: `DeliveryCounter.PopulateSaveData` (DeliveryCounter.cs:157-185) y `KitchenActor` (KitchenActor.cs:777-806) serializan platos como `ReadyDishSaveEntry` **sin ningún campo de misión**. `pendingDeliveries` no se toca (no es serializable).
5. Carga: `QuestManager.HandleSaveLoaded` (QuestManager.cs:195) → `ReloadQuestsFromSave` (QuestManager.cs:197-209) solo recarga el progreso de misiones (`LoadQuests`), **no rehidrata** `pendingDeliveries` ni los vínculos plato-misión.
6. Carga de platos: `DeliveryCounter.RestoreFromSave` (DeliveryCounter.cs:188-228) recrea cada `DishInstance` con `newDish.Setup(recipe)` (línea 214) y restaura estado térmico/dressing, **sin vincular misión alguna**. El WorkerController recupera `carryingDish`/`kitchenCarriedDishes` del mismo modo, sin misión.

**Resultado:** tras `cocinar → guardar/salir → volver → entregar`, el plato entregado no está en `pendingDeliveries` (tabla vacía tras la recarga), `HandleDishDelivered` sale por `!pendingDeliveries.TryGetValue(dish, out var eligible)` (QuestManager.cs:1253) y el progreso de la misión "Descubrir receta" **no cuenta**.

---

## 3. Escenario concreto de reproducción

1. Aceptar una misión de tipo `DescubrirRecetaExperimentando` con `targetID` = ID de una receta (p. ej. `rec_completo_italiano`).
2. Cocinar ese plato en una estación (`CookingStation.CollectFinishedDish` → `RecordCookedDish`). El plato queda vinculado en `pendingDeliveries`.
3. Guardar partida y salir al menú / cerrar el juego.
4. Cargar la partida. El plato reaparece en el mostrador del delivery (`DeliveryCounter.RestoreFromSave`) o en mano del trabajador (`kitchenCarriedDishes`), pero **sin misión asociada**.
5. Entregar el plato (`HandleDishDelivered`). No hay entrada en `pendingDeliveries` → `ApplyQuestProgress` nunca se invoca → la misión no avanza y no se puede reclamar (`IsReadyToClaim` compara `q.currentProgress >= required`, QuestManager.cs:1217-1222).

---

## 4. Arreglo mínimo propuesto (solo lectura de código; escribir únicamente el informe)

No modificar lógica de juego ni romper `SaveData` ni saves existentes. Los cambios son aditivos y null-safe.

### 4.1. SaveData.cs — añadir campo opcional al entry de plato

`Assets/_Projet/Scripts/Save/SaveData.cs:61-74` (`ReadyDishSaveEntry`):

```csharp
public class ReadyDishSaveEntry
{
    public string recipeID;
    public string appliedDressingID;
    public float dressingTipBonus;
    public float heatLevel = 1.0f;
    public int slotIndex;
    public bool kitchenMasteryCredited;
    // --- NUEVO: vínculo opcional con misión activa (Descubrir/Cook) ---
    public string linkedQuestID = "";   // null-safe: "" / null = sin misión
    // ----------------------------------------------------------------
    public PreparedDishState preservationState = PreparedDishState.Legacy;
    public long stateChangedTimestampSeconds;
    public int reheatCount;
}
```

*Razón:* campo opcional con valor por defecto `""`; saves viejos lo leen como `null`/`""` sin romper la deserialización JSON ni `OnAfterDeserialize`/constructor existente.

### 4.2. DeliveryCounter.cs — serializar y restaurar el vínculo

`DeliveryCounter.PopulateSaveData` (DeliveryCounter.cs:171-182): añadir `linkedQuestID = d.linkedQuestID` (requiere que `DishInstance` exponga el campo/propiedad; ver 4.3).

`DeliveryCounter.RestoreFromSave` (DeliveryCounter.cs:205-226): tras `newDish.Setup(recipe)`, restaurar `newDish.linkedQuestID = entry.linkedQuestID;` si no está vacía.

### 4.3. DishInstance.cs — campo de vínculo en tiempo de ejecución

Añadir en `Assets/_Projet/Scripts/Cooking/DishInstance.cs` (clase, cerca de los campos de objetivo, líneas 17-20):

```csharp
// ID de misión activa vinculada a este plato (DescubrirRecetaExperimentando).
// Solo runtime; se persiste a través de ReadyDishSaveEntry.linkedQuestID.
public string linkedQuestID = "";
```

### 4.4. KitchenActor.cs — serializar plato cargado del trabajador con misión

`KitchenActor` (líneas 777-806) al agregar `new ReadyDishSaveEntry { ... }` para `kitchenCarriedDishes`: incluir `linkedQuestID = d.linkedQuestID`.

### 4.5. QuestManager.cs — rehidratar pendingDeliveries al cargar

`QuestManager.ReloadQuestsFromSave` (QuestManager.cs:197-209) o un nuevo método invocado desde `HandleSaveLoaded`: tras recargar misiones activas, reconstruir `pendingDeliveries` a partir de los platos restaurados que tengan `linkedQuestID` válido, asociando cada `DishInstance` con la(s) `ActiveQuest` cuyo `questData.questID == entry.linkedQuestID` y `questType == DescubrirRecetaExperimentando`.

Alternativa más local: en `DeliveryCounter.RestoreFromSave`, tras crear cada `newDish` con `linkedQuestID` seteado, llamar a un método público de `QuestManager` (p. ej. `RegisterDishQuestLink(DishInstance, string questID)`) que haga `pendingDeliveries.GetOrCreateValue(dish).Add(quest)`.

### 4.6. Migración de saves viejos

Como `linkedQuestID` tiene valor por defecto `""`, saves con versión `< 16` (o sin el campo) se deserializan sin misión asociada; no hay pérdida de datos ni excepciones. No es necesario incrementar `CURRENT_SAVE_VERSION` salvo que el equipo decida marcar la migración explícitamente.

---

## 5. Evidencia de archivo:línea (resumen)

| Elemento | Archivo:Línea | Qué hace / qué falta |
|---|---|---|
| `DishInstance` clase | DishInstance.cs:8 | Sin campo `questID`/`linkedQuestID` |
| Campos objetivo NonSerialized | DishInstance.cs:17-20 | `targetCustomer`, `targetTable`, `targetDinerOrder`, `isReserved` — no persisten |
| `pendingDeliveries` | QuestManager.cs:111-112 | `ConditionalWeakTable` solo RAM; no serializada |
| `RecordCookedDish` | QuestManager.cs:1236-1248 | Crea vínculo plato→misión en sesión |
| `HandleDishDelivered` | QuestManager.cs:1250-1259 | Valida entrega contra `pendingDeliveries`; falla tras recarga |
| `IsReadyToClaim` | QuestManager.cs:1217-1222 | `currentProgress >= required` — nunca avanza si no hay progreso |
| `HandleSaveLoaded` | QuestManager.cs:195 | → `ReloadQuestsFromSave`; no rehidrata plato-misión |
| `ReloadQuestsFromSave` | QuestManager.cs:197-209 | Solo recarga progreso de misiones |
| `ReadyDishSaveEntry` | SaveData.cs:61-74 | **Sin campo de misión** (este es el dato faltante) |
| `deliveryCounterDishes` / `kitchenCarriedDishes` | SaveData.cs:341-342 | Listas que serializan platos sin misión |
| `PopulateSaveData` | DeliveryCounter.cs:157-185 | Serializa platos sin `linkedQuestID` |
| `RestoreFromSave` | DeliveryCounter.cs:188-228 | Recrea platos sin vínculo de misión |
| Guardado plato trabajador | KitchenActor.cs:777-806 | Serializa `kitchenCarriedDishes` sin misión |

---

## 6. Conclusión

El dato exacto que no se guarda/restaura es el **ID de misión vinculada al plato** (`linkedQuestID`/`questID`). Ni `DishInstance` lo expone, ni `ReadyDishSaveEntry` lo serializa, ni `pendingDeliveries` se reconstruye al cargar. El arreglo mínimo es añadir un campo opcional null-safe `linkedQuestID` en `ReadyDishSaveEntry` (SaveData.cs:61-74), propagarlo en `DeliveryCounter.PopulateSaveData` / `RestoreFromSave` y `KitchenActor`, exponerlo en `DishInstance`, y rehidratar `pendingDeliveries` en `QuestManager.HandleSaveLoaded`/`ReloadQuestsFromSave` al cargar la partida. Todo es aditivo y no rompe saves existentes ni `SaveData`.
