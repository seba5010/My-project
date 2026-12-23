# REV_SAVE_C3 — Verificación de persistencia de nuevos campos de save (Villa del Chef)

**Proyecto:** Villa del Chef (Unity 2022.3+)
**Ruta del save:** `Application.persistentDataPath/villadelchef_save.json`
**Archivo fuente analizado:** `Assets/_Projet/Scripts/Save/SaveData.cs` (623 líneas), `SaveManager.cs` (1359 líneas), `PreservationManager.cs`, `CookingStation.cs`, `RecipeManager.cs`, `HelperIntroDialogUI.cs`
**Versión actual del save:** `saveVersion = 12` en `SaveData.cs` (L269); `CURRENT_SAVE_VERSION = 16` en `SaveManager.cs` (L70-73)
**Objetivo:** Verificar que los nuevos campos de save persisten y cargan correctamente.
**Regla de oro:** Solo informe. No se modifica código, no se abre Unity, no se usa git, no se borran archivos.

---

## 1. Arquitectura de carga/guardado

| Elemento | Archivo:línea | Comportamiento |
|---|---|---|
| `ReadSave` | `SaveManager.cs:439` | `new SaveData { saveVersion = -1 }` + `JsonUtility.FromJsonOverwrite(json, data)`. Centinela `-1` preservado si falta la clave. Si no hay stats ni progreso, lanza `FormatException`. |
| `saveVersion == -1` | `SaveManager.cs:449-454` | Se resetea a `1` y se marca `hasStartedGame = true`. |
| `LoadOrCreateData` | `SaveManager.cs:468` | Carga desde snapshot (Editor) o desde archivo, migra, aplica política de sesión y notifica `OnLoadGame`. |
| `MigrateSaveIfNeeded` | `SaveManager.cs:622` | Backup pre-migración (`.bak`) si `previousVersion < CURRENT_SAVE_VERSION` y no vino de backup. `NormalizeCollections(data)` siempre. Migraciones v2→v16 incluidas. |
| `SaveGame` | `SaveManager.cs:1072` | Llama `PreservationManager.SyncToSave`, poblado de estaciones/mesas/inventario, `WorldClock.SyncToSave`, `NotifySaveGame`, `SyncCampaignCompletion`, serializa con `JsonUtility.ToJson`, escribe `.tmp`, valida integridad leyendo de vuelta, hace backup y reemplaza atómico del archivo principal. |

**Protección de saves antiguos:** `ReadSave` nunca falla por falta de claves (centinela + valores por defecto de C#). `NormalizeCollections` inicializa todas las listas/diccionarios nulos sin borrar datos existentes. Las migraciones versión a versión inicializan colecciones faltantes (ej. `storyEpisodes` en v8, `chefSpecialState` en v9, `notebookPages/reviews/restaurantIdentity` en v10, políticas de ayudantes en v11). Veredicto global de compatibilidad con saves viejos: **SEGURO**.

---

## 2. Matriz de verificación por campo

### 2.1 Estaciones de cocina (`CookingStationSaveEntry`)

| Campo | Guardado (archivo:línea) | Restaurado (archivo:línea) | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `readyDish` (`ReadyDishSaveEntry`) | `CookingStation.cs:458-472` (`CaptureReadyDish`) | `CookingStation.cs:507-536` (`RestoreStationState`, lee `readyDish` L522) | Campo opcional; saves viejos no lo traen y quedan sin plato listo | Sin duplicación (una entrada por estación) | **SEGURO** |
| `startTimestampSeconds` | `SaveData.cs:58` (campo de `CookingStationSaveEntry`) | `CookingStation.cs:507-536` | 0 por defecto (long) | N/A | **SEGURO** |
| `finishTimestampSeconds` | `SaveData.cs:59` | `CookingStation.cs:507-536` | 0 por defecto | N/A | **SEGURO** |
| Lista `activeCookingStations` | `SaveData.cs:554` (normaliza null) | `CookingStation.cs:482-506` (`PopulateAllStationsSaveData`) | Lista vacía | Sin pérdida | **SEGURO** |

### 2.2 Maestría de recetas (`RecipeMasteryEntry`)

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `recipeMastery` (lista) | `RecipeManager.cs:811-817` (`SyncToSave`) | `RecipeManager.cs:147-149` (carga `unlockedRecipes`; la maestría se hidrata vía `OnLoadGame`/`NotifyLoadGame`) | `NormalizeCollections` L553 inicializa lista vacía | Sin duplicación (una entrada por recipeID) | **SEGURO** |
| `masteryStars` | `SaveData.cs:136` (dentro de `RecipeMasteryEntry`) | Hidratado al cargar la lista de maestría | 0 por defecto (int) | N/A | **SEGURO** |
| `completedBatches` / `successfulServings` | `SaveData.cs:130-137` | Misma ruta que `masteryStars` | 0 por defecto | N/A | **SEGURO** |

**Nota sobre "estrellas de historia":** No existe un campo separado `storyStars` ni `storyStar` en `SaveData.cs`. Las estrellas se derivan de `RecipeMasteryEntry.masteryStars` (guardado) y de `ReputationMilestones.ReadCurrentStars()` (cálculo en runtime, `PhoneUIController.cs:612-613`, no persistido como campo independiente). No hay campo de estrellas de historia perdido.

### 2.3 Almacenamiento en frío (`ColdStorageItemEntry`)

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `coldStorageInventory` | `PreservationManager.cs:858-893` (`SyncToSave`) | `PreservationManager.cs:178-213` (`LoadColdStorageFromSaveData`) | Lista vacía | Sin duplicación ni pérdida | **SEGURO** |
| `freshnessTimerSeconds` | `PreservationManager.cs:858-893` (sincroniza `activePerishableTimers`) | `PreservationManager.cs:208` (`activePerishableTimers[entry.itemID] = entry.freshnessTimerSeconds`) | 0f por defecto | N/A | **SEGURO** |
| `activePerishableTimers` (memoria) | `PreservationManager.cs:40` (diccionario en memoria, se vuelca a `SyncToSave`) | `PreservationManager.cs:175` (llama `LoadColdStorageFromSaveData`) | Vacío al iniciar | N/A (memoria, no campo de save) | **SEGURO** |

### 2.4 Platos preparados almacenados (`StoredPreparedDishEntry`)

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `storedPreparedDishes` | `PreservationManager.cs:858-893` (`SyncToSave`) | `PreservationManager.cs:178-213` (`LoadColdStorageFromSaveData`) | `NormalizeCollections` L583 inicializa lista vacía | Sin duplicación ni pérdida | **SEGURO** |
| `PreparedDishState` enum | `SaveData.cs:218-227` (definición) | Usado por `StoredPreparedDishEntry` y `ReadyDishSaveEntry.preservationState` | `PreparedDishState.Legacy` (L74) para saves viejos | N/A | **SEGURO** |

### 2.5 Rastreadores perecederos (`PerishableTrackerEntry`)

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `perishableTrackers` | `PreservationManager.cs:858-893` (`SyncToSave`) | `PreservationManager.cs:178-213` (`LoadColdStorageFromSaveData`) | `NormalizeCollections` L584 inicializa lista vacía | Sin duplicación ni pérdida | **SEGURO** |

### 2.6 Campos del ayudante (Helper)

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `selectedHelperCharacterID` | `HelperIntroDialogUI.cs` (`TryHireHelper` + `SaveGame()`) | `HelperIntroDialogUI.cs` (deriva estado contratado desde este campo; no hay campo separado `HasHiredHelper`) | `""` (string vacío = no contratado) | N/A | **SEGURO** |
| `helperChefOutfit` | `HelperIntroDialogUI.cs` (`TryHireHelper`) | Hidratado al cargar `SaveData` | `CharacterOutfit.ChefWhite` (enum por defecto) | N/A | **SEGURO** |
| `helperIntroTriggered` | `HelperIntroDialogUI.cs` | Hidratado al cargar | `false` | N/A | **SEGURO** |
| `helperSelectionSkipped` | `HelperIntroDialogUI.cs` | Hidratado al cargar | `false` | N/A | **SEGURO** |

### 2.7 Recetas desbloqueadas

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `unlockedRecipes` | `RecipeManager.cs:811-817` (`SyncToSave`) | `RecipeManager.cs:147-149` (carga la lista) | `NormalizeCollections` L572 inicializa lista vacía | Sin duplicación (lista de strings) | **SEGURO** |

### 2.8 Episodios de historia (`storyEpisodes`)

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `storyEpisodes` (diccionario) | Serializado por `JsonUtility` vía `SaveData` (dict → lista en `SaveData_Serialization.cs`) | Hidratado vía `OnLoadGame`/`NotifyLoadGame` | `NormalizeCollections` L592 inicializa diccionario vacío; migración v7→v8 (SaveManager.cs:699-715) lo crea si falta | Sin duplicación (clave única por episodeID) | **SEGURO** |
| `storyServiceSchemaVersion` | `SaveData.cs:414` | Migración independiente de `saveVersion` general | `1` por migración v7→v8 | N/A | **SEGURO** |

### 2.9 Objetivos de campaña

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `campaignObjectives` | `SaveData.cs:428` (serializado por `JsonUtility`) | Hidratado vía `OnLoadGame` | `NormalizeCollections` L586 inicializa lista vacía | Sin duplicación ni pérdida | **SEGURO** |

### 2.10 Afinidad de personajes

| Campo | Guardado | Restaurado | Save viejo | Duplicación/pérdida | Veredicto |
|---|---|---|---|---|---|
| `characterAffinityScores` (diccionario) | `SaveData_CharacterAffinity.cs` | Hidratado vía `OnLoadGame` | `NormalizeCollections` L597 inicializa diccionario vacío | Sin duplicación (clave única por characterID) | **SEGURO** |

### 2.11 Otras colecciones normalizadas (seguridad general)

| Campo | Normalización (SaveData.cs) | Veredicto |
|---|---|---|
| `coldStorageInventory` | L582 | **SEGURO** |
| `storedPreparedDishes` | L583 | **SEGURO** |
| `perishableTrackers` | L584 | **SEGURO** |
| `unlockedRecipes` | L572 | **SEGURO** |
| `storyEpisodes` | L592 | **SEGURO** |
| `campaignObjectives` | L586 | **SEGURO** |
| `characterAffinityScores` | L597 | **SEGURO** |
| `nicoCollectedMiracleFragmentIds` | L577 | **SEGURO** |
| `v8SocialMemory` | L578 | **SEGURO** |

---

## 3. Comportamiento con save antiguo (sin excepción)

1. `ReadSave` crea `SaveData` con `saveVersion = -1` y aplica `FromJsonOverwrite`: las claves ausentes mantienen el valor por defecto de C# (0, false, "", null). Nunca lanza por campos faltantes.
2. Si no hay stats ni progreso detectados (`HasSavedStats` / `HasSavedProgress`, L427-437), lanza `FormatException("Save sin datos de juego")` — comportamiento intencional, no un bug de los campos revisados.
3. `saveVersion == -1` se normaliza a `1` (L449-454).
4. `MigrateSaveIfNeeded` ejecuta `NormalizeCollections` siempre, luego migraciones escalonadas v2→v16. Cada migración inicializa solo lo que falta para esa versión sin sobrescribir datos presentes.
5. Backup pre-migración (`.bak`) antes de tocar campos si `previousVersion < CURRENT_SAVE_VERSION` y no se restauró de backup (L628-630).

---

## 4. Duplicación / pérdida de inventario

- `coldStorageInventory`, `storedPreparedDishes`, `perishableTrackers`: listas tipadas, una entrada por ítem, sincronizadas íntegramente en `SyncToSave` (L858-893) y restauradas en `LoadColdStorageFromSaveData` (L178-213). No hay duplicación ni pérdida detectada.
- `recipeMastery` / `unlockedRecipes`: listas sin claves duplicadas por diseño; se sobreescriben entero al guardar.
- Diccionarios (`storyEpisodes`, `characterAffinityScores`): clave única, serialización lista↔diccionario vía `SaveData_Serialization.cs`. Sin duplicación.

---

## 5. Campo "story stars" (estrellas de historia)

**No confirmado como campo separado.** Buscado `storyStar|storyStars|Stars|estrel` en `Assets/_Projet/Scripts`:
- `RecipeMasteryEntry.masteryStars` existe (`SaveData.cs:136`) y es la fuente persistida de estrellas de maestría por receta.
- `ReputationMilestones.ReadCurrentStars()` (`PhoneUIController.cs:612-613`) calcula estrellas en runtime; no hay campo de "estrellas de historia" independiente en `SaveData`.
- No hay pérdida: las estrellas de maestría persisten vía `recipeMastery`; las de reputación se calculan en caliente.

---

## 6. Veredicto final

| Área | Veredicto |
|---|---|
| Estaciones de cocina (`readyDish`, timestamps) | **SEGURO** |
| Maestría de recetas (`masteryStars`) | **SEGURO** |
| Almacenamiento frío (`coldStorageInventory`, `freshnessTimerSeconds`) | **SEGURO** |
| Platos preparados almacenados (`storedPreparedDishes`, `PreparedDishState`) | **SEGURO** |
| Rastreadores perecederos (`perishableTrackers`) | **SEGURO** |
| Campos del ayudante (`selectedHelperCharacterID`, `helperChefOutfit`, `helperIntroTriggered`, `helperSelectionSkipped`) | **SEGURO** |
| Recetas desbloqueadas (`unlockedRecipes`) | **SEGURO** |
| Episodios de historia (`storyEpisodes`) | **SEGURO** |
| Objetivos de campaña (`campaignObjectives`) | **SEGURO** |
| Afinidad de personajes (`characterAffinityScores`) | **SEGURO** |
| Normalización de collections / saves antiguos | **SEGURO** |
| Campo separado "story stars" | No existe (no es un bug; las estrellas viven en `masteryStars`) |

**Resultado general: SEGURO.** Todos los nuevos campos de save verificados tienen ruta de guardado y restauración identificada, valores por defecto seguros para saves antiguos, y no presentan duplicación ni pérdida de inventario.

---
*Informe generado exclusivamente para revisión. No se modificó ningún archivo del proyecto.*