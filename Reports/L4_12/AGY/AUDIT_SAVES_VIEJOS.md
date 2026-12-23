# AUDIT_SAVES_VIEJOS — Auditoría de carga de saves antiguos (compatibilidad hacia atrás)

**Proyecto:** Villa del Chef (Unity 2022.3+, C#)  
**Ruta del save:** `Application.persistentDataPath/villadelchef_save.json` (JSON)  
**SaveData.saveVersion por defecto:** 12  
**CURRENT_SAVE_VERSION (SaveManager):** 16  
**R29:** Radio Elqui persiste aparte en `Application.persistentDataPath/RadioElqui/musica_usuario.json` — NO se toca `SaveData.cs` para datos de la radio.  
**Tipo de informe:** SOLO LECTURA. Ningún archivo modificado.  
**Formato de tabla:** `archivo:linea | campo | protegido si/no | riesgo | arreglo sugerido`  
**Definición de Riesgo Alto:** excepción o pérdida de datos al cargar un save viejo.

---

## 1. Resumen ejecutivo

El sistema de persistencia (`SaveManager.cs` + `SaveData.cs`) está **bien blindado contra referencias nulas** en carga: todas las colecciones, diccionarios y objetos anidados de `SaveData` se inicializan inline (`new List<>()` / `new Dictionary<>()` / `new Tipo()`) y `NormalizeCollections()` (líneas 545-620) las re-protege con `if (x == null) x = new ...()` tras la deserialización JSON. `PreservationManager.cs` también null-chequea `coldStorageInventory`, `storedPreparedDishes` y `perishableTrackers` en `LoadColdStorageFromSaveData`.

Los **riesgos reales** no son excepciones por `null`, sino **semánticos por campos ausentes en saves antiguos** que `JsonUtility.FromJsonOverwrite` deja en su valor por defecto de C# (`""`, `0`, `false`, `default`), y **gaps de migración de versión** (no hay bloque explícito para v3→v7; los saves intermedios caen en el bloque genérico `v < 16` que solo cubre v7→v8 en adelante). Además hay campos escalares y de identidad de ayuda que `NormalizeCollections` NO toca y que dependen de bloques de migración condicionales.

**Riesgo Alto (Alto):** gap de migración v3→v7 (saves intermedios no migran campos introducidos entre esas versiones), e identidad del helper (`selectedHelperCharacterID`) perdida para saves previos a ese campo.  
**Riesgo Medio:** defaults vacíos/cero de temporada (`currentSeason`, `dayOfSeason`), nombre del jugador y personaje seleccionado solo poblados si `hasStartedGame`, y flags de ayuda/`dailyBonusClaimedToday` sin protección de normalización.  
**Riesgo Bajo:** colecciones nulas (mitigado por inicializadores inline + `NormalizeCollections`), respaldo `.bak` y centinela `saveVersion = -1`.

---

## 2. Tabla de auditoría campo a campo

### 2.1 SaveData.cs — campos de colección (protegidos)

| archivo:linea | campo | protegido si/no | riesgo | arreglo sugerido |
|---|---|---|---|---|
| Assets/_Projet/Scripts/Save/SaveData.cs:321 | `inventory` (List) | Sí (inicializador inline + NormalizeCollections l.560) | Bajo | Ninguno; mantener |
| SaveData.cs:324 | `phoneShopOrders` (List) | Sí (inline + l.579) | Bajo | Ninguno |
| SaveData.cs:325 | `phoneChatMessages` (List) | Sí (inline + l.580) | Bajo | Ninguno |
| SaveData.cs:327 | `phoneCartItems` (List) | Sí (inline + l.581) | Bajo | Ninguno |
| SaveData.cs:330 | `coldStorageInventory` (List) | Sí (inline + l.582; PreservationManager l.178) | Bajo | Ninguno |
| SaveData.cs:331 | `storedPreparedDishes` (List) | Sí (inline + l.583; PreservationManager l.178) | Bajo | Ninguno |
| SaveData.cs:332 | `perishableTrackers` (List) | Sí (inline + l.584; PreservationManager l.178) | Bajo | Ninguno |
| SaveData.cs:335 | `unlockedRecipes` (List<string>) | Sí (inline + l.572) | Bajo | Ninguno |
| SaveData.cs:343 | `placedFurniture` (List) | Sí (inline + l.549) | Bajo | Ninguno |
| SaveData.cs:344 | `pendingFurnitureToPlace` (List<string>) | Sí (inline + l.550) | Bajo | Ninguno |
| SaveData.cs:347 | `activeCookingStations` (List) | Sí (inline + l.554) | Bajo | Ninguno |
| SaveData.cs:348 | `deliveryCounterDishes` (List) | Sí (inline + l.555) | Bajo | Ninguno |
| SaveData.cs:349 | `kitchenCarriedDishes` (List) | Sí (inline + l.551) | Bajo | Ninguno |
| SaveData.cs:350 | `waitingDiners` (List) | Sí (inline + l.557) | Bajo | Ninguno |
| SaveData.cs:351 | `tableServings` (List) | Sí (inline + l.558) | Bajo | Ninguno |
| SaveData.cs:352 | `surfaceSlotHosts` (List) | Sí (inline + l.559) | Bajo | Ninguno |
| SaveData.cs:353 | `recipeMastery` (List) | Sí (inline + l.553) | Bajo | Ninguno |
| SaveData.cs:356 | `cropPlots` (List) | Sí (inline + l.561) | Bajo | Ninguno |
| SaveData.cs:359 | `quests` (List) | Sí (inline + l.562) | Bajo | Ninguno |
| SaveData.cs:372 | `vendors` (List) | Sí (inline + l.569) | Bajo | Ninguno |
| SaveData.cs:375 | `applianceJobs` (List) | Sí (inline + l.552) | Bajo | Ninguno |
| SaveData.cs:376 | `craftingStations` (List) | Sí (inline + l.570) | Bajo | Ninguno |
| SaveData.cs:379 | `unlockedExpansions` (List<string>) | Sí (inline + l.571) | Bajo | Ninguno |
| SaveData.cs:533 | `albumPostals` (List) | Sí (inline + l.609) | Bajo | Ninguno |
| SaveData.cs:539 | `albumNotifiedFlags` (List<string>) | Sí (inline + l.610) | Bajo | Ninguno |
| SaveData.cs:547-548 | `kitchenToolsOwned`, `kitchenToolUses` | Sí (l.547-548) | Bajo | Ninguno |
| SaveData.cs:585 | `dailyMenuSpecialRecipeIDs` (List<string>) | Sí (l.585) | Bajo | Ninguno |
| SaveData.cs:586 | `campaignObjectives` (List) | Sí (l.586) | Bajo | Ninguno |
| SaveData.cs:573 | `unlockedMiracles` (List<string>) | Sí (l.573) | Bajo | Ninguno |
| SaveData.cs:574 | `recipeBookFavorites` (List<string>) | Sí (l.574) | Bajo | Ninguno |
| SaveData.cs:575-578 | `experimentRecords`, `discoveredRecipeFragments`, `nicoCollectedMiracleFragmentIds`, `v8SocialMemory` | Sí (`??=` l.575-578) | Bajo | Ninguno |
| SaveData.cs:616 | `claimedSeasonalEventRewards` (List<string>) | Sí (l.616) | Bajo | Ninguno |
| SaveData.cs:603 | `reviews` (List) | Sí (l.603) | Bajo | Ninguno |
| SaveData.cs:604 | `villageMessages` (List) | Sí (l.604) | Bajo | Ninguno |
| SaveData.cs:607-608 | `radioHeadlines`, `radioNotifiedFlags` | Sí (l.607-608) | Bajo | Ninguno |
| SaveData.cs:590-597 | `merchantRelationships`, `merchantStoryChapters`, `storyEpisodes`, `regularCustomers`, `notebookPages`, `workerPolicies`, `workerBlockReasons`, `characterAffinityScores` (Diccionarios) | Sí (l.590-597) | Bajo | Ninguno |
| SaveData.cs:600-602 | `chefSpecialState`, `miseEnPlacePlan`, `restaurantIdentity` (Objetos) | Sí (l.600-602) | Bajo | Ninguno |

### 2.2 SaveData.cs — campos escalares / strings (protección parcial)

| archivo:linea | campo | protegido si/no | riesgo | arreglo sugerido |
|---|---|---|---|---|
| SaveData.cs:~278 | `saveVersion` | Parcial (centinela -1 en ReadSave; migración obliga a 16) | Medio | Validar rango mínimo en carga; rechazar saves corruptos antes de migrar |
| SaveData.cs:~289 | `hasStartedGame` | No (solo se setea en migración v1→v2 si hay progreso) | Medio | Default explícito `false` + normalización |
| SaveData.cs:~290 | `starterItemsGranted` | No (solo en migración v1→v2) | Medio | Default explícito `false` |
| SaveData.cs:~305 | `playerCharacterLocked` | No (setea en v2→v3 solo si `hasStartedGame`) | Medio | Default explícito |
| SaveData.cs:~306 | `prologueCompleted` | No (setea en v2→v3 condicional) | Medio | Default explícito |
| SaveData.cs:~307 | `prologueStep` | No | Bajo | Default 0 explícito |
| SaveData.cs:~308 | `selectedPlayerCharacterID` | No (default `""` si vacío en v2→v3) | Medio | Default `"alex"` fuera del condicional `hasStartedGame` |
| SaveData.cs:~309 | `selectedHelperCharacterID` | **No** (no está en NormalizeCollections; default `""`) | **Alto** | Añadir a NormalizeCollections o default seguro; migrar helper preexistente |
| SaveData.cs:~309 | `helperChefOutfit` | No (default `ChefWhite`) | Bajo | Default explícito |
| SaveData.cs:~310-311 | `helperIntroTriggered`, `helperSelectionSkipped` | No (default `false`) | Bajo | Default explícito |
| SaveData.cs:~312 | `customersServedTotal` | No (default `0`) | Bajo | Default explícito |
| SaveData.cs:~313 | `restaurantOpen` | Parcial (Forzado `false` en ApplySessionLoadPolicy l.635; setea en v2→v3) | Bajo | Ninguno |
| SaveData.cs:~338 | `hasSavedFurnitureLayout` | No (default `false`) | Bajo | Default explícito |
| SaveData.cs:~341 | `starterLayoutInitialized` | No (default `false`) | Bajo | Default explícito |
| SaveData.cs:~342 | `starterLayoutVersion` | No (default `0`) | Bajo | Default explícito |
| SaveData.cs:~361 | `pinnedQuestID` | Sí (`""` si null, l.563) | Bajo | Ninguno |
| SaveData.cs:~364 | `dailyQuestsDay` | Sí (`<0 → 0`, l.566) | Bajo | Ninguno |
| SaveData.cs:~365 | `dailyQuestIDs` | Sí (l.564) | Bajo | Ninguno |
| SaveData.cs:~366 | `dailyCompletedQuestIDs` | Sí (l.565) | Bajo | Ninguno |
| SaveData.cs:~367 | `dailyStreak` | Sí (`<0 → 0`, l.567) | Bajo | Ninguno |
| SaveData.cs:~368 | `lastDailyStreakDay` | Sí (`<0 → 0`, l.568) | Bajo | Ninguno |
| SaveData.cs:~369 | `dailyBonusClaimedToday` | **No** (default `false`, no está en NormalizeCollections) | Bajo | Añadir a NormalizeCollections |
| SaveData.cs:~382 | `currentSeason` | Sí (`""` si vacío, l.613) | Medio | Default estación válida si vacío en save antiguo |
| SaveData.cs:~383 | `seasonProgress` | Sí (`<0 → 0`, l.614) | Bajo | Ninguno |
| SaveData.cs:~384 | `dayOfSeason` | Sí (`<0 → 0`, l.615) | Bajo | Ninguno |
| SaveData.cs:~619 | `currentSceneName` | Sí (`""` si null, l.619) | Bajo | Ninguno |

### 2.3 SaveManager.cs — lógica de carga y migración

| archivo:linea | campo/función | protegido si/no | riesgo | arreglo sugerido |
|---|---|---|---|---|
| SaveManager.cs:489 | `ReadSave` (centinela `saveVersion = -1`) | Sí | Bajo | Mantener; verificar que nunca se guarde con -1 |
| SaveManager.cs:526 | `LoadOrCreateDataCore` (fallback a `.bak`) | Sí | Bajo | Mantener |
| SaveManager.cs:679 | `MigrateSaveIfNeeded` | Parcial | **Alto** | **Gap de migración v3→v7: no hay bloques explícitos para versiones intermedias; saves en v3-v6 saltan al bloque genérico `v < 16` que solo cubre v7→v8 en adelante.** Añadir bloques v3→v4, v4→v5, v5→v6, v6→v7 o un fallback que inicialice campos faltantes de ese rango. |
| SaveManager.cs:694-722 | Migración v1→v2 (`hasStartedGame`, `starterItemsGranted`) | Sí (condicional a progreso) | Medio | Documentar que saves sin progreso quedan con defaults |
| SaveManager.cs:724-750 | Migración v2→v3 (prólogo, `playerName`, `selectedPlayerCharacterID`, `restaurantOpen`) | Sí (condicional a `hasStartedGame`) | Medio | `playerName`/`selectedPlayerCharacterID` solo defaultan si hay progreso; saves muy antiguos quedan vacíos |
| SaveManager.cs:752-942 | Bloque `v < CURRENT_SAVE_VERSION` (v7→v8 … v15→v16) | Parcial | **Alto** | **Asume que el save ya pasó por v7; no inicializa campos creados entre v3 y v7.** Revisar y cubrir todo el rango v3→16. |
| SaveManager.cs:936-940 | Migración v15→v16 (`usarCompresion = true`) | Sí | Bajo | Ninguno |
| SaveManager.cs:946 | `PersistMigratedData` (sin `SaveGame()` completo) | Sí (por diseño) | Bajo | Mantener |
| SaveManager.cs:632-636 | `ApplySessionLoadPolicy` (forza `restaurantOpen = false`) | Sí | Bajo | Ninguno |
| SaveManager.cs:643-657 | `NotifyLoadGame` (try-catch por listener) | Sí | Bajo | Ninguno |
| SaveManager.cs:1176-1301 | `SaveGame` (atómico `.tmp` → `.old` fallback) | Sí | Bajo | Ninguno |
| SaveManager.cs:1416-1438 | `ResetSaveData` (borra save + `.bak`) | Sí | Bajo | Ninguno |

### 2.4 PreservationManager.cs — fríos y perecederos en carga

| archivo:linea | campo/función | protegido si/no | riesgo | arreglo sugerido |
|---|---|---|---|---|
| PreservationManager.cs:140 | `HandleSaveLoaded` → `LoadColdStorageFromSaveData` | Sí | Bajo | Ninguno |
| PreservationManager.cs:178 | `LoadColdStorageFromSaveData(save)` | Sí | Bajo | Null-chequea `coldStorageInventory`, `storedPreparedDishes`, `perishableTrackers` |
| PreservationManager.cs:572 | `EvaluatePreparedDishState(entry)` | Sí | Bajo | Null-check en entry |
| PreservationManager.cs:703 | `ReheatStoredDish(entry)` | Sí | Bajo | `if (entry == null ...) return null;` |

### 2.5 Otros managers (ya revisados, referencia)

| archivo:linea | campo/función | protegido si/no | riesgo | arreglo sugerido |
|---|---|---|---|---|
| InventoryManager.cs | `LoadFromSaveOrDefaults`, `save.inventory ??= new List<>()` | Sí | Bajo | Ninguno |
| RecipeMasteryManager.cs | `ReadRecords` (null-check `save.recipeMastery`) | Sí | Bajo | Ninguno |
| WorkerManager.cs | `SyncWorkerBlockReasonsToSave` (`data.workerBlockReasons ??= new Dictionary<>()`) | Sí | Bajo | Ninguno |
| ExpansionManager.cs | `ApplyExpansion` usa `unlockedExpansions` de SaveData | Sí (lista protegida) | Bajo | Ninguno |
| QuestManager.cs | `CompleteQuest` / `SyncToSave` / merchant fields | Sí | Bajo | Ninguno |
| QuestManager.cs:2228-2230 | `merchantRelationships`, `merchantStoryChapters` reasignados en `SyncToSave` | Sí | Bajo | Ninguno |

---

## 3. Hallazgos críticos (riesgo Alto)

### 3.1 Gap de migración de versión v3 → v7 (SaveManager.cs l.752-942)

El bloque `if (data.saveVersion < CURRENT_SAVE_VERSION)` (l.752) comienza su comentario en "Migración v7 → v8" y sus cuerpos explícitos cubren v7→v8 … v15→v16. No existe bloque explícito para v3→v4, v4→v5, v5→v6, v6→v7. Un save antiguo en v3, v4, v5 o v6 saltaría directamente al bloque genérico, que **no inicializa campos introducidos entre v3 y v7** (por ejemplo, identidad de helper, expansión de campos de cocina, etc.).

**Riesgo:** Alto — pérdida de datos o estado inconsistente al cargar saves de versiones intermedias.  
**Arreglo:** Añadir bloques de migración explícitos v3→v4, v4→v5, v5→v6, v6→v7, o al menos un bloque de inicialización de defaults para todo campo cuyo versión de introducción esté entre 3 y 7 antes de aplicar el bloque v<16.

### 3.2 Identidad del helper perdida (SaveData.cs ~l.308)

`selectedHelperCharacterID` se declara como `string selectedHelperCharacterID = "";` pero **no aparece en `NormalizeCollections`** ni tiene un bloque de migración dedicado. Un save previo a la introducción de este campo quedará con `""`, perdiendo la referencia al ayudante contratado.

**Riesgo:** Alto — el jugador pierde su ayudante contratado al cargar un save viejo.  
**Arreglo:** Añadir `selectedHelperCharacterID` a `NormalizeCollections` (o default seguro) y un bloque de migración que lo rellene si hay un helper activo en el save antiguo.

---

## 4. Hallazgos medios

| # | Campo/área | Riesgo | Comentario |
|---|---|---|---|
| M1 | `currentSeason = ""`, `dayOfSeason = 0` (SaveData.cs l.382-384) | Medio | Save antiguo sin temporada queda vacío; lógica estacional puede desajustarse. NormalizeCollections deja `""` (l.613). Considerar default de estación válida. |
| M2 | `playerName`, `selectedPlayerCharacterID` solo defaultan si `hasStartedGame` (SaveManager.cs l.728-738) | Medio | Saves muy antiguos sin progreso quedan con nombre/personaje vacíos. |
| M3 | `dailyBonusClaimedToday` no está en NormalizeCollections | Bajo-Medio | Default `false`; salvo que se intente cobrar dos veces en un día (bajo impacto). |
| M4 | `saveVersion` centinela `-1` en ReadSave (SaveManager.cs l.489) | Bajo | Correcto para detectar saves ausentes/corruptos; asegurar que nunca se persista `-1`. |

---

## 5. Hallazgos bajos (mitigados)

Todas las colecciones, diccionarios y objetos de `SaveData` están protegidos por inicializadores inline **y** por `NormalizeCollections()` (l.545-620). `PreservationManager.cs` null-chequea las listas de frío en carga. No se detectan excepciones por `null` al cargar saves antiguos.

---

## 6. Conclusión y recomendaciones

1. **Cerrar el gap v3→v7** en `MigrateSaveIfNeeded` (SaveManager.cs l.752-942) antes de lanzar la versión 16 en producción.
2. **Proteger `selectedHelperCharacterID`** en `NormalizeCollections` y/o migración, para no perder ayudantes en saves viejos.
3. **Definir default de estación** (`currentSeason`) cuando venga vacío, para evitar desajustes estacionales.
4. Mantener la estrategia actual de respaldo `.bak`, centinela `-1` y `NotifyLoadGame` con try-catch por listener (buenas prácticas ya implementadas).
5. **No tocar `SaveData.cs` para datos de Radio Elqui** (R29): la radio persiste en `musica_usuario.json` aparte.

---

**Fin del informe.** Ruta: `Reports/L4_12/AGY/AUDIT_SAVES_VIEJOS.md`. Solo lectura; ningún archivo de código modificado.
