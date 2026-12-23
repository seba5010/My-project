# Revisión técnica B2, B7 y Platos-Misión 3 (`REV_CODEX_B27`)

Fecha: 22 de diciembre de 2026.  
Alcance: revisión de solo lectura sobre los cambios descritos en `Reports/L4_12/AGY/FIX_B2_B7.md` y `Reports/L4_12/AGY/FIX_PLATOS3.md` (`SaveData.cs`, `CookingStation.cs`, `QuestManager.cs`, `RecipeMasteryManager.cs`, `DeliveryCounter.cs`, `PendientesB2B7EditModeTests.cs` y `PlatosMisionPersistenciaEditModeTests.cs`).  
Veredicto general: **APROBADO** — no se detectaron bugs bloqueantes ni fallos en EditMode; se dejan dos observaciones menores no bloqueantes.

---

## 1. Excepciones nulas al cargar saves viejos

**Estado: Correcto (sin NRE detectados).**

- `Assets/_Projet/Scripts/Save/SaveData.cs:57,62-75`: `CookingStationSaveEntry.readyDish` es opcional y `ReadyDishSaveEntry` mantiene valores por defecto seguros (`linkedQuestIDs == null`, `preservationState = PreparedDishState.Legacy`, `reheatCount = 0`).
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:518-533`: `RestoreStationState` valida `dish != null && dish.recipeID == recipe.recipeID` antes de leer `readyDish` y `RestorePendingQuestLinks` (`474-480`) corta si `deferredQuestIDs == null || manager == null || !manager.QuestsLoaded`.
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:214-254`: `RestoreFromSave` inicializa `data.deliveryCounterDishes ??= new List<Save.ReadyDishSaveEntry>()`, comprueba `entry.linkedQuestIDs != null && entry.linkedQuestIDs.Count > 0` y valida `manager != null && manager.QuestsLoaded`.
- `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs:118-138`: `ReadRecords` comprueba `save != null && save.recipeMastery != null` y descarta entradas nulas o sin `recipeID`.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1824`: `SyncOneTimeQuestProgress` valida `SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null`.

---

## 2. Platos que pierden o duplican misiones

**Estado: Correcto (con una observación menor de borde).**

- `Assets/_Projet/Scripts/Managers/QuestManager.cs:112,1248-1304`: `pendingDeliveries` usa `ConditionalWeakTable<DishInstance, string>` (un único `questID` por instancia). `RegisterDish` (`1274-1287`) vincula solo la primera misión pendiente válida (`IsPendingDishQuest`) en el orden de `activeQuests` y sale con `break`; un segundo registro sobre el mismo `DishInstance` se ignora. `GetLinkedQuestIDs` (`1248-1259`) solo exporta un ID si la misión sigue pendiente. `HandleDishDelivered` (`1290-1300`) elimina el vínculo antes de llamar a `ApplyQuestProgress`, y `ApplyQuestProgress` (`1306-1358`) corta el ciclo con `break` al acreditar `linkedQuestID`.
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:458-480,522-532`: `CaptureReadyDish` conserva `deferredQuestIDs` si `QuestManager` aún no cargó, o consulta `GetLinkedQuestIDs(finishedDish)`. `RestorePendingQuestLinks` se ejecuta al restaurar la estación, al finalizar `QuestManager.ReloadQuestsFromSave` (`QuestManager.cs:214-215`) y en `CookingStation.OnEnable` (`CookingStation.cs:71`) si la estación estaba desactivada.
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:192-207,253,279,285,375,418`: `RemoveDishAt` elimina la clave de `deferredLinks` al retirar, descartar o vencer un plato. `RestorePendingQuestLinks` solo registra platos vivos presentes en `readyDishes` y vacía `deferredLinks`.

### Observación menor (no bloqueante)
- **Escenario**: `Assets/_Projet/Scripts/Cooking/CookingStation.cs:340-344,365` (`TakeFinishedDish` → `ResetStation`). Si en una escena una estación restaurara `deferredQuestIDs` antes de que `QuestManager.ReloadQuestsFromSave()` haya corrido (`QuestsLoaded == false`) y un actor recogiera el plato físicamente antes de esa carga, `ResetStation()` limpiaría `deferredQuestIDs = null` sin haber transferido el vínculo a `pendingDeliveries`. En el flujo normal `QuestManager.Start()` corre al iniciar la escena antes de cualquier recogida manual o de IA, por lo que no afecta la partida real.

---

## 3. Estrellas de maestría contadas de más

**Estado: Correcto (con una observación menor de visualización en vivo).**

- `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs:118-154`: `ReadRecords` colapsa filas duplicadas de un mismo `recipeID` usando `Mathf.Max(existing.successfulServings, servings)`, respeta el respaldo `preparationCount` solo si `successfulServings <= 0` y recalcula estrellas con `CalculateStarsFromServings`. `TotalStarsForSave(SaveData save)` (`146-154`) solo consulta `_instance.GetTotalMasteryStars()` cuando `ReferenceEquals(_instance.loadedSave, save)`, evitando arrastrar estrellas de una partida anterior al cambiar de save.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1822-1826,1849-1859`: `SyncOneTimeQuestProgress` acota el objetivo inicial con `Mathf.Min(RecipeMasteryManager.TotalStarsForSave(save), Mathf.Max(1, q.questData.requiredAmount))` (`requiredAmount = 5` en `Assets/_Projet/Resources/Quests/story_11_maestria.asset:17`) y nunca reduce `q.currentProgress`.

### Observación menor (no bloqueante)
- **Escenario**: `Assets/_Projet/Scripts/Managers/QuestManager.cs:1331-1335` (`ApplyQuestProgress`). Al subir estrellas en vivo (`OnStarUpgraded`), `ReachTotalMasteryStars` asigna `q.currentProgress = Mathf.Max(q.currentProgress, amount)` sin `Mathf.Min(..., required)`, a diferencia de `SyncOneTimeQuestProgress` (`1825`). Si el jugador pasa de 4 a 7 estrellas totales antes de reclamar Historia 11, `currentProgress` puede quedar en `7` en lugar de `5` hasta que `CompleteQuest` lo normalice. `IsReadyToClaim` (`>= required`) sigue siendo exacto y no se entregan estrellas extra.

---

## 4. Aviso de misión lista repetido

**Estado: Correcto.**

- `Assets/_Projet/Scripts/Managers/QuestManager.cs:1851-1859`: `SyncOneTimeQuestProgress` evalúa `bool wasReady = IsReadyToClaim(q);`, asigna `q.currentProgress = targetProgress` y solo dispara `GameEvents.TriggerQuestReadyToClaim(q.questData)` cuando `!wasReady && IsReadyToClaim(q)`. El progreso queda persistido vía `SyncToSave()` (`1863` / `1057`), por lo que recargas sucesivas (`ReloadQuestsFromSave`) no repiten el aviso.

---

## 5. Fugas de referencias

**Estado: Correcto.**

- `Assets/_Projet/Scripts/Managers/QuestManager.cs:112`: `pendingDeliveries` utiliza `ConditionalWeakTable<DishInstance, string>`, por lo que las instancias destruidas no quedan retenidas.
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:192-207`: `RemoveDishAt` usa `!ReferenceEquals(dish, null)` para eliminar de `deferredLinks` incluso objetos destruidos por Unity, y `RestorePendingQuestLinks` limpia el diccionario con `deferredLinks.Clear()`.
- `Assets/_Projet/Scripts/Core/Editor/PendientesB2B7EditModeTests.cs:24-44,120` y `Assets/_Projet/Scripts/Core/Editor/PlatosMisionPersistenciaEditModeTests.cs:26-49,237`: usan `EditModeStaticScope` (aislando singletons, eventos, `CookingStation.allActiveStations` y `KitchenActor`), reparentan los platos extraídos a `host.transform` o los destruyen en `finally` con `Object.DestroyImmediate`.

---

## 6. Pruebas EditMode (`Awake` y `Start` no corren) y veracidad de aserciones

**Estado: Correcto (verificado por análisis estático; Unity no fue ejecutado).**

- `PendientesB2B7EditModeTests.cs` (7 casos) y `PlatosMisionPersistenciaEditModeTests.cs` (7 casos) crean `host` con `SetActive(false)` e invocan explícitamente los puntos de entrada de carga y guardado (`ReloadQuestsFromSave`, `RestoreStationState`, `RestoreFromSave`, `LoadFromSaveData`, `PopulateAllStationsSaveData`, `PopulateSaveData`), sin depender de `Awake()` ni `Start()`.
- Se comprobó la coherencia de los assets reales cargados por las pruebas:
  - `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_01.asset`: `questType: 16` (`DescubrirRecetaExperimentando`), `targetID: rec_humitas`, `requiredAmount: 1`, `isPartOfArc: 1`.
  - `Assets/_Projet/Resources/Recipes/rec_humitas.asset`: `requiredStation: 0` (compatible con `stationType` por defecto en `CookingStation`).
  - `Assets/_Projet/Resources/Quests/story_11_maestria.asset`: `questType: 9` (`ReachTotalMasteryStars`), `requiredAmount: 5`, `requiredLevel: 6`, `prerequisiteQuestIDs: [story_10_lucas]`.
- Las aserciones de ambos archivos de prueba son consistentes con la implementación revisada. Queda pendiente su ejecución en Unity Test Runner (EditMode).
