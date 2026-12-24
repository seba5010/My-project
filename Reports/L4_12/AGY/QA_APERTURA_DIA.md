# QA_APERTURA_DIA — Revisión, Correcciones y Pruebas del Ciclo de Apertura y Día

## 1. Alcance y Estado de Revisión
Se auditó el ciclo completo de apertura/cierre del restaurante, reloj del mundo, admisión de comensales, misiones diarias, trabajadores y sincronización de HUD sin modificar `SaveData`, escenas, arte, recompensas ni fórmulas de economía:
- [RestaurantOperatingManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs)
- [WorldClockManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/WorldClockManager.cs)
- [CustomerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/CustomerManager.cs)
- [QuestManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/QuestManager.cs)
- [WorkerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/WorkerManager.cs)
- [HUDController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/HUDController.cs)
- [SaveManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Save/SaveManager.cs)

Al revisar el `git diff` completo previo a redactar este informe, no se detectaron cambios a medias en las piezas intervenidas por esta tarea.

---

## 2. Bugs Confirmados y Corregidos (con Archivo y Línea)

### 2.1 Reloj del mundo desincronizado tras recargar/nueva partida y avance en pausa o escenas no jugables
- **Archivo**: [WorldClockManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/WorldClockManager.cs)
- **Problemas confirmados**:
  1. `Update()` solo comprobaba `if (isClockPaused) return;`, permitiendo que el reloj avanzara si `PauseMenuUI.IsPaused` estaba activo, `Time.timeScale <= 0f`, o en escenas no jugables (`00_Boot`, `01_MainMenu`, `03_Prologue`).
  2. Al cargar una partida o reiniciar a nueva partida, `WorldClockManager` (`DontDestroyOnLoad`) no escuchaba `SaveManager.OnLoadGame` ni exponía un método de recarga determinista, y si `save.dailyMenuSpecialRecipeIDs` venía vacío conservaba en memoria los `dailyMenuSpecials` previos.
  3. `LoadClockFromSave()` llamaba incondicionalmente a `SyncToSave()` aunque `save.worldClockInitialized` ya fuera `true`.
- **Correcciones aplicadas**:
  - **Líneas 5 y 9**: importación de `UnityEngine.SceneManagement` y `VillaDelChef.UI`.
  - **Línea 65**: campo `private SaveManager boundSaveManager;`.
  - **Líneas 82-86** (`OnDestroy`): desuscripción segura `boundSaveManager.OnLoadGame -= HandleSaveLoaded`.
  - **Líneas 90-117** (`Start`, `BindSaveManager`, `HandleSaveLoaded`, `ReloadFromSave`): suscripción a `SaveManager.OnLoadGame` y método público `ReloadFromSave()` que reinicia `minuteTimer = 0f`, recarga día/hora/especiales desde el save, reevalúa la franja horaria con `suppressEvents: true` y dispara `GameEvents.TriggerClockTick(...)`.
  - **Líneas 119-130 y 140** (`ShouldTickClock`, `Update`): reemplazo de la guarda simple por `ShouldTickClock()` (valida `isClockPaused`, `PauseMenuUI.IsPaused`, `Time.timeScale <= 0f`, `realSecondsPerGameMinute <= 0f` y excluye `00_Boot`, `01_MainMenu` y `03_Prologue`).
  - **Líneas 351-354** (`LoadClockFromSave`): limpieza explícita `dailyMenuSpecials = new List<string>();` cuando `save.dailyMenuSpecialRecipeIDs` es nulo o vacío.
  - **Línea 358** (`LoadClockFromSave`): `if (!save.worldClockInitialized) SyncToSave();` para evitar escrituras redundantes en saves ya inicializados.

### 2.2 Reloj en memoria sin recargar al crear un save nuevo por defecto
- **Archivo**: [SaveManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Save/SaveManager.cs)
- **Problema confirmado**: `CreateDefaultSave()` reiniciaba los datos en `SaveData`, pero si `WorldClockManager.Instance` ya existía en escena no lo sincronizaba antes de persistir.
- **Corrección aplicada**:
  - **Líneas 1476-1479** (`CreateDefaultSave`): invocación a `worldClock.ReloadFromSave()` cuando `WorldClockManager.Instance != null` antes de `SaveGame()`.

### 2.3 Reservas residuales de trabajadores al cerrar el restaurante
- **Archivo**: [WorkerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/WorkerManager.cs)
- **Problema confirmado**: al completarse el cierre del turno (`RestaurantOperatingState.Closed`), `WorkerManager` no liberaba automáticamente las reservas activas de los trabajadores (`WorkerController.ReleaseReservations()`).
- **Corrección aplicada**:
  - **Línea 27**: campo `private RestaurantOperatingManager subscribedOperatingManager;`.
  - **Líneas 46-51** (`Start`) y **Líneas 62-66** (`OnDestroy`): suscripción y desuscripción a `RestaurantOperatingManager.Instance.OnOperatingPhaseChanged += HandleOperatingPhaseChanged`.
  - **Líneas 76-91** (`HandleOperatingPhaseChanged`, `ReleaseAllWorkerReservations`): al recibir `RestaurantOperatingState.Closed`, ejecuta `ReleaseAllWorkerReservations()` sobre todos los `activeWorkers` no nulos.

---

## 3. Comportamientos Verificados Sin Bugs y Cambios de Otros Agentes (Según `git diff`)
Para distinguir claramente los cambios de esta tarea respecto del trabajo concurrente en el repositorio:
- **`RestaurantOperatingManager.cs`**:
  - Las transiciones `Opening -> Open`, `Closing -> Closed`, `CompleteCloseIfEmpty()`, `ToggleOperatingState()` (basado en `State`) y `ReevaluateOperatingState()` se verificaron correctas sin cambios de esta tarea.
  - *Cambios de otros agentes en diff*: el watchdog de cierre (`closingMinutes`, `exitGraceSeconds`, `closingElapsed`, `exitsRequested`, `TickClosing` en líneas 22-25, 98-129 y 241-242) corresponde a **Codex**; las llamadas a `AudioManager.Instance.PlayServiceSfx(...)` (líneas 145 y 162) corresponden a la tarea de audio/SFX.
- **`SaveManager.cs` y `QuestManager.cs`**:
  - El refresco de misiones diarias de `QuestManager` en `GameEvents.OnNewDay` se verificó correcto sin cambios propios.
  - *Cambios de otros agentes en diff*: el guardado diferido (`RequestSaveSoon`, `TickSaveSoon`, `SaveSoonDebounceSeconds`, `IsLoadingSession` en `SaveManager.cs` líneas 92-120, 288-289, 371-410, 431 y `QuestManager.cs` línea 1500) corresponde a **Codex**; las condiciones `ReachRecipeStars` / `MasterRecipe` (`QuestManager.cs` líneas 1881-1890) corresponden a maestría/progresión; la limpieza de `VDC_MusicVolume` / `VDC_SfxVolume` (`SaveManager.cs` líneas 1412-1413) corresponde a audio/ajustes.
- **`CustomerManager.cs`**:
  - `CanAdmitCustomers`, el tope de 2 clientes simultáneos en niveles 1 y 2 (`SpawnLimit`) y la detección de duplicados con `IsFriendCurrentlyCustomer` se verificaron correctos sin cambios propios.
  - *Cambios de otros agentes en diff*: la carga perezosa desde `CharacterCatalog` y limpieza de caché (`TrimUnusedCharacterCache`, `ReleaseCustomerCharacterIfUnused`, `CollectProtectedCharacterIds`) corresponden a optimización de memoria/pool de elenco.
- **`HUDController.cs`**:
  - `BindOperatingManager` y `OnOpenCloseClicked` (sincronización de texto `CERRADO` / `ABIERTO` / `CERRANDO`) se verificaron correctos sin cambios propios.
  - *Cambios de otros agentes en diff*: `scaler.screenMatchMode` (línea 554) corresponde a adaptación de pantallas Android.

---

## 4. Pruebas Agregadas
Se creó [AperturaDiaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/AperturaDiaEditModeTests.cs) (`[Category("QA_APERTURA_DIA")]`) con 10 pruebas EditMode:
1. `OpenRestaurant_DoesNotOpenTwice_AndEmitsSingleTransition` — verifica idempotencia de `OpenRestaurant()` y secuencia única `Opening -> Open`.
2. `CloseRestaurant_WithActiveCustomer_EntersClosing_ThenClosedWhenCustomerLeaves` — verifica transición a `Closing` con cliente activo y cierre diferido a `Closed` al vaciarse.
3. `HUDButton_ReflectsOperatingState_AfterLoadAndToggle` — valida etiquetas `CERRADO` / `ABIERTO` / `CERRANDO` en `HUDController`.
4. `WorldClockManager_ShouldTickClock_FalseWhenPausedOrZeroTimeScale` — valida pausa por `isClockPaused`, `Time.timeScale == 0f` y `PauseMenuUI.IsPaused`.
5. `WorldClockManager_AdvanceGameMinute_ChangesDayOnceAtMidnight` — verifica cruce de medianoche (`1439 -> 0`), incremento de día y emisión única de `GameEvents.OnNewDay`.
6. `WorldClockManager_ReloadFromSave_UpdatesClockAndClearsStaleSpecials` — verifica recarga de hora/día desde `SaveData` y limpieza de `dailyMenuSpecials`.
7. `CustomerManager_CanAdmitCustomers_RespectsClosedStateAndLevel1And2Cap` — valida bloqueo estando cerrado y tope de 2 clientes en niveles 1 y 2.
8. `QuestManager_OnNewDay_RefreshesDailyQuests` — verifica renovación de misiones diarias al cambiar de día.
9. `WorkerManager_OnClosed_ReleasesAllWorkerReservations` — valida que `HandleOperatingPhaseChanged(RestaurantOperatingState.Closed)` devuelva a los trabajadores a `WorkerState.Idle`.
10. `MidShiftLoad_ApplySessionLoadPolicy_RestoresClosedStateAndPreventsDuplicateCustomers` — valida política de carga en mitad de turno (`restaurantOpen = false`, inicio en `Closing` si hay `waitingDiners`) y detección de cliente activo con `IsFriendCurrentlyCustomer`.

---

## 5. Qué Quedó Descartado
- No se modificaron `SaveData`, recompensas, fórmulas de economía, arte ni escenas (`.unity`).
- No se intervinieron los cambios de otros agentes en `RestaurantOperatingManager` (watchdog de cierre de Codex), `SaveManager` / `QuestManager` (guardado diferido `RequestSaveSoon` de Codex), `CustomerManager` (caché de `CharacterCatalog`) ni `HUDController` (`CanvasScaler`).
- No se ejecutó Unity ni el Test Runner en vivo por restricción de la tarea; la verificación de compilación se realizó mediante `precompila.py`.

---

## 6. Verificación (`python Reports/Dispatch/precompila.py`)
Resultado observado tras revisar todos los archivos:
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (134 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
