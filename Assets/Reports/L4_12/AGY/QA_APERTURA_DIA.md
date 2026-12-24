# Informe QA: Ciclo de Apertura y del Día (`QA_APERTURA_DIA`)

## 1. Alcance de la Revisión
Se auditó en código el ciclo completo de apertura, jornada y cambio de día del restaurante sin ejecutar Unity ni modificar arte, escenas, `SaveData`, recompensas o fórmulas de economía:
- **Botón ABIERTO/CERRADO del HUD**: `HUDController` y `RestaurantHUDPresentation`
- **Estado operativo**: `RestaurantOperatingManager` (`Closed`, `Opening`, `Open`, `Closing`; sin modificar el watchdog de cierre `CIERRE_SIN_CLIENTES_ATASCADOS`)
- **Reloj del mundo**: `WorldClockManager` (avance de minutos, cambio de día, pausa y persistencia)
- **Admisión de clientes**: `CustomerManager` (`CanAdmitCustomers`, `SpawnLoop`, `SpawnLimit`, `RestoreWaitingDiners`)
- **Misiones diarias**: `QuestManager` (`HandleNewDay`, `EnsureDailyQuests`)
- **Ayudante**: `WorkerManager` y `WorkerController` (`HandleOperatingPhaseChanged`, `ReleaseAllWorkerReservations`)
- **Carga a mitad de jornada**: `SaveManager` (`ApplySessionLoadPolicy`, `CreateDefaultSave`), `RestaurantOperatingManager.Start`, `CustomerManager.RestoreWaitingDiners`

---

## 2. Hallazgos y Bugs Confirmados

### Bug 1 (Confirmado): `WorldClockManager` seguía avanzando en menú principal/prólogo/boot y no validaba pausa de `PauseMenuUI`
- **Archivo**: `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- **Causa raíz**: `WorldClockManager` usa `DontDestroyOnLoad(gameObject)` en `Awake()`. Al volver desde el restaurante a `01_MainMenu` (`PauseMenuUI.SaveAndReturnToMenu()`), `Time.timeScale` vuelve a `1f` y `isClockPaused` seguía en `false`. `WorldClockManager.Update()` solo revisaba `if (isClockPaused) return;`, por lo que el reloj continuaba avanzando en `01_MainMenu`, `00_Boot` y `03_Prologue`, y tampoco comprobaba `PauseMenuUI.IsPaused` ni `Time.timeScale <= 0f` o `realSecondsPerGameMinute <= 0f`.
- **Corrección mínima**: Se agregó `ShouldTickClock()` en `WorldClockManager` para detener el reloj cuando `isClockPaused`, `PauseMenuUI.IsPaused`, `Time.timeScale <= 0f`, `realSecondsPerGameMinute <= 0f`, o cuando la escena activa es `00_Boot`, `01_MainMenu` o `03_Prologue`.

### Bug 2 (Confirmado): `WorldClockManager` persistente (`DontDestroyOnLoad`) no recargaba al cargar partida y contaminaba partidas nuevas
- **Archivos**: `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`, `Assets/_Projet/Scripts/Save/SaveManager.cs`
- **Causa raíz**:
  1. `WorldClockManager` solo invocaba `LoadClockFromSave()` en `Start()` y no estaba suscrito a `SaveManager.OnLoadGame`. Si sobrevivía vía `DontDestroyOnLoad` tras volver al menú y se cargaba otro guardado, conservaba el día y hora de la sesión anterior.
  2. `LoadClockFromSave()` no reiniciaba `minuteTimer` ni limpiaba `dailyMenuSpecials` cuando `save.dailyMenuSpecialRecipeIDs` venía vacío.
  3. Al iniciar una nueva partida (`SaveManager.ResetSaveData()` -> `CreateDefaultSave()` -> `SaveGame()`), `SaveGame()` llamaba a `WorldClockManager.Instance.SyncToSave()`, escribiendo el día y hora de la sesión previa dentro del nuevo guardado.
- **Corrección mínima**:
  - En `WorldClockManager`: se extrajo `ReloadFromSave()` (reinicia `minuteTimer = 0f`, recarga desde guardado, reevalúa franja horaria y emite `GameEvents.TriggerClockTick`), se limpió `dailyMenuSpecials` cuando el save no trae especiales, y se suscribió a `SaveManager.OnLoadGame` (con desuscripción en `OnDestroy`).
  - En `SaveManager.CreateDefaultSave()`: se invoca `worldClock.ReloadFromSave()` antes de `SaveGame()` cuando `WorldClockManager.Instance != null`.

---

## 3. Puntos Verificados sin Bug (Comportamiento Correcto)

1. **Botón ABIERTO/CERRADO y `RestaurantOperatingManager`**:
   - `OpenRestaurant()` ignora llamadas si `State` ya es `Open` o `Opening` (no abre dos veces).
   - `ToggleOperatingState()` usa `State` como fuente autoritativa (`Open`/`Opening` -> `CloseRestaurant()`, `Closed`/`Closing` -> `OpenRestaurant()`).
   - `CloseRestaurant()` con clientes activos pasa a `Closing` y completa a `Closed` cuando `ActiveCustomerCount == 0` (protegido por `awaitingWaitingDinersRestore` durante la carga).
   - `HUDController` se vincula a `OnOperatingPhaseChanged` y actualiza `openCloseText` (`ABRIENDO`, `ABIERTO`, `CERRANDO`, `CERRADO`) tanto en `BindOperatingManager` como tras la carga.
2. **`CustomerManager` (admisión y tope por nivel)**:
   - `CanAdmitCustomers` exige `RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen`.
   - `SpawnLimit` limita a `Mathf.Min(2, maxSimultaneousCustomers)` (2 clientes simultáneos) para niveles 1 y 2.
   - `RestoreWaitingDiners` y `RestoreDinersAtTables` verifican `IsFriendCurrentlyCustomer` y `!chair.isOccupied` para evitar duplicados al cargar a mitad de jornada.
3. **Cambio de día y misiones diarias**:
   - `WorldClockManager.AdvanceGameMinute()` incrementa `currentDay` una sola vez al cruzar `1440` (`00:00`) y dispara `GameEvents.TriggerNewDay(currentDay)`.
   - `QuestManager.HandleNewDay` llama a `EnsureDailyQuestsForDay(newDay)`, limpia las diarias previas y selecciona 3 nuevas misiones para el nuevo día.
4. **Ayudante al abrir y cerrar**:
   - `WorkerManager.HandleOperatingPhaseChanged` libera todas las reservas (`ReleaseAllWorkerReservations()`) cuando el estado pasa a `RestaurantOperatingState.Closed`.
5. **Carga a mitad de jornada**:
   - `SaveManager.ApplySessionLoadPolicy` fija `data.restaurantOpen = false` (`ADR-ORDER-01`).
   - `RestaurantOperatingManager.Start()` arranca en `Closing` si hay `waitingDiners` pendientes en el guardado, o en `Closed` si no hay comensales pendientes.

---

## 4. Pruebas EditMode Agregadas y Verificación de Compilación

- **Archivo de pruebas**: `Assets/_Projet/Scripts/Core/Editor/AperturaDiaEditModeTests.cs` (`[Category("QA_APERTURA_DIA")]`, con mock de `SaveManager`, sin `DontDestroyOnLoad`, usando miembros públicos o reflexión `Public | NonPublic | Instance`).
- **Compilación (`python Reports/Dispatch/precompila.py`)**:
  - `Assembly-CSharp`: **0 errores**
  - `Assembly-CSharp-Editor`: **0 errores**
  - `Jugador-PC`: **0 errores**
  - `Jugador-Android`: **0 errores**
