# QA_CIERRE_DIA — Revisión del Ciclo de Día de Servicio

**Fecha:** 2026-12-23  
**Alcance:** Revisión estática de scripts (sin ejecución de Unity) y creación de pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/QaCierreDiaEditModeTests.cs`.

---

## 1. Lo Revisado

### 1.1 Apertura y cierre del restaurante (botón `ABIERTO` del HUD)
- `Assets/_Projet/Scripts/UI/HUDController.cs` (`OnOpenCloseClicked`, `BindOperatingManager`, `UpdateOperatingStateDisplay`) y `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` (`ApplyOperatingPhase`):
  - El botón consulta y alterna `RestaurantOperatingManager.ToggleOperatingState()` usando `State` como fuente autoritativa (`Opening` / `Open` -> `CloseRestaurant()`; `Closing` / `Closed` -> `OpenRestaurant()`).
  - La etiqueta del botón refleja `"ABRIENDO"`, `"ABIERTO"`, `"CERRANDO"` y `"CERRADO"`.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`:
  - `OpenRestaurant()` transiciona `Closed -> Opening -> Open`.
  - `CloseRestaurant()` transiciona a `Closing` si hay clientes activos (`HasActiveCustomers`), o directamente a `Closed` si no hay ninguno.

### 1.2 Reloj del juego
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`:
  - `AdvanceGameMinute()` incrementa `currentMinutesOfDay`; al llegar a `1440` reinicia a `0`, incrementa `currentDay`, actualiza especiales del día, llama `SyncToSave()` (actualizando `gameDay`, `currentDay`, `gameTimeMinutes` y `dayTimeSeconds`) y emite `GameEvents.TriggerNewDay(currentDay)`.
  - `Update()` respeta `isClockPaused` y `Time.deltaTime`.
- `Assets/_Projet/Scripts/UI/DayNightClockUI.cs`:
  - Suscrito a `GameEvents.OnClockTick` y `GameEvents.OnMealIntervalChanged`. Formatea la hora en 12h AM/PM (`12:00 AM`, etc.) y `Día {day} • {intervalShort}`.

### 1.3 Bloqueo de nuevos clientes y salida de clientes sentados al cerrar
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs`:
  - `SpawnLoop()` y `CanAdmitCustomers(int)` verifican `RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen`. En estado `Closing` o `Closed`, `IsOpen` es `false`, por lo que no se admiten nuevos clientes individuales ni grupos.
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` y `CustomerPartyController.cs` *(solo lectura)*:
  - Los clientes sentados continúan su ciclo normal (`WaitingForOrderTaking` con timeout de seguridad de 25 s -> `WaitingForFood` con paciencia -> `Eating` / `Paying` -> `LeaveRestaurantRoutine()`).
  - `LeaveRestaurantRoutine()` camina a `exitGridPos` (o celdas adyacentes; si no hay ruta, despawnea en sitio sin quedarse atascado) y dispara `GameEvents.TriggerCustomerLeft(this)`.
  - `CustomerManager.HandleCustomerLeft` remueve al cliente de `activeCustomers` y `RestaurantOperatingManager.LateUpdate()` ejecuta `CompleteCloseIfEmpty()`, completando `Closing -> Closed`.

### 1.4 Resumen de fin de turno (`ShiftSummaryService`, `DayStatsTracker`, `DaySummaryUI`)
- `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`:
  - Registra `Income` (`CoinSource.Venta`), `Tips` (`CoinSource.Propina`), `CustomersServed` (`GameEvents.OnCustomerServed` con `satisfied == true`), `MiraclesUsed` y `QuestsProgressed`.
  - Excluye `CoinSource.Reembolso`, `CoinSource.VentaMueble` y `CoinSource.Recompensa` de ingresos/propinas.
- `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs`:
  - Registra resultados únicos por `outcomeId` (`servedOrders`, `abandonedOrders`, `averageWaitSeconds`).
  - Al recibir `Closed`, programa `CloseAfterFrame()` para capturar resultados del mismo frame y expone `GetCurrentSummarySnapshot()` mientras cierra.
- `Assets/_Projet/Scripts/UI/DaySummaryUI.cs`:
  - Formatea moneda con `ChileanCurrency.Format(...)` (`$1.250`, `$250`, cultura `es-CL`).
  - Muestra ingresos, clientes atendidos, propinas, milagros usados, pedidos atendidos, espera promedio, estrellas, misiones avanzadas y objetivo de mañana.

### 1.5 Unicidad del resumen por cierre / día
- `DaySummaryUI.HandleOperatingPhaseChanged`: solo llama `Show()` cuando `nextState == RestaurantOperatingState.Closed && wasActiveService` (`Open` o `Closing` previo). Cierres repetidos o `ReevaluateOperatingState()` en estado `Closed` no vuelven a mostrar el panel.
- `ShiftSummaryService.CloseShiftImmediate`: verifica `if (!shiftOpen) return LatestSummary;`, por lo que `OnSummaryReady` se dispara una sola vez por turno.

### 1.6 Guardado al terminar el día
- `RestaurantOperatingManager`:
  - `SetOperatingPhase` llama `PersistState()` (`save.SaveData.restaurantOpen = isOpen; save.SaveGame()`) cuando cambia `isOpen`.
  - `CompleteCloseIfEmpty()` al pasar de `Closing -> Closed` también llama `PersistState()` si no se guardó ya en ese mismo frame (`lastPersistFrame != Time.frameCount`).
- `DayStatsTracker`: al pasar de `Open`/`Closing` a `Closed`, guarda el resumen del día en `PlayerPrefs` (`VDC_DayHistory`, últimos 7 días).

### 1.7 Reinicio de contadores al día siguiente
- `DayStatsTracker.HandleOperatingPhaseChanged(RestaurantOperatingState.Open)` llama `Reset()`, dejando `Income`, `Tips`, `CustomersServed`, `MiraclesUsed` y `QuestsProgressed` en `0`.
- `DaySummaryUI.HandleOperatingPhaseChanged(RestaurantOperatingState.Open)` oculta el panel si estaba visible (`Hide()`) y limpia `latestShiftSummary`.
- `ShiftSummaryService.BeginShift` limpia `outcomes`, `recordedOutcomeIds` y `LatestSummary`.

---

## 2. Bugs Encontrados y Observaciones

No se encontraron errores críticos bloqueantes en el flujo principal; los casos borde principales ya cuentan con guardas implementadas. Se documentan dos observaciones menores (sin cambios de código por ser de bajo riesgo / fuera de alcance):

1. **Observación menor (recuperación tardía en `HUDController`)**: Si `RestaurantOperatingManager` no existiera al inicio y fuese creado tardíamente por `HUDController.ResolveOperatingManager(createIfMissing: true)`, `DayStatsTracker` y `ShiftSummaryService` no se re-adjuntan automáticamente en ese clic (en flujo normal `RestaurantBootstrap.SetupMVP()` crea `RestaurantOperatingManager` antes de inicializar ambos, por lo que no ocurre en escena estándar).
2. **Pendiente / fuera de alcance**: No se modificó ningún archivo en `Assets/_Projet/Scripts/Customers/` ni `Chapter*.cs`; el comportamiento de salida de clientes se verificó por lectura estática.

---

## 3. Correcciones Realizadas

- **Código de producción**: Sin cambios necesarios (código existente consistente con los contratos de ciclo de día).
- **Pruebas EditMode**: Se creó [QaCierreDiaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/QaCierreDiaEditModeTests.cs) con 5 pruebas:
  1. `AperturaYCierre_ToggleOperatingState_ActualizaEstadoYGuarda`
  2. `RelojDelJuego_AvanzaMedianoche_IncrementaDiaYActualizaHUD`
  3. `AlCerrarConClientesActivos_NoAdmiteNuevosYCierraAlSalirElUltimo`
  4. `ResumenFinDeTurno_MuestraIngresosClientesPropinasEnFormatoChilenoUnaSolaVez`
  5. `DiaSiguiente_AlReabrirRestaurante_ReiniciaContadoresYOcultaResumen`

---

## 4. Verificación

- Unity no fue ejecutado (según restricción de la tarea).
- Miembros públicos referenciados en `QaCierreDiaEditModeTests.cs` verificados por lectura/grep en sus respectivos scripts.
