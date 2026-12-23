# REV_TURNO_DIA — Revisión del Ciclo de Turno y Día

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Alcance editable**: `RestaurantOperatingManager.cs`, `DayStatsTracker.cs`, `ShiftSummaryService.cs` y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/`

## 1. Hallazgos por Criterio (archivo:línea)

### 1.1 Apertura del restaurante (botón ABIERTO) y máximo de 2 clientes en niveles 1–2
- `Assets/_Projet/Scripts/UI/HUDController.cs:528`: el botón `Btn_OpenCloseRestaurant` invoca `RestaurantOperatingManager.ToggleOperatingState()`.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:94-105, 123-135`: `OpenRestaurant()` transiciona `Opening -> Open`, limpia `serviceCloseCompleted` y `awaitingWaitingDinersRestore`, persiste `restaurantOpen = true` y publica `OnOperatingStateChanged(true)` y `OnOperatingPhaseChanged(Open)`.
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:480-495`: `SpawnLimit` aplica `level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers`, y `CanAdmitCustomers(int count)` verifica `RestaurantOperatingManager.Instance.IsOpen` y `count <= SpawnLimit - ActiveCustomerCount`.
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:380-430`: `SpawnLoop()` respeta además `maxCustomersDuringFirstWindow = 2` durante la rampa inicial (`firstServiceWindowSeconds = 30f`).
- **Estado**: OK (sin bugs).

### 1.2 Cierre del restaurante: detiene admisión nueva y deja terminar a los presentes
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:107-121`: `CloseRestaurant()` transiciona a `Closing` si `HasActiveCustomers` es verdadero, o directamente a `Closed` si no hay clientes activos.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:193-208`: en `Closing`, `isOpen` pasa inmediatamente a `false` (`nextIsOpen = phase == RestaurantOperatingState.Open`), lo que bloquea nuevas admisiones en `CustomerManager.CanAdmitCustomers`.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:79-84, 141-165`: `HandleCustomerLeft` y `LateUpdate` llaman a `CompleteCloseIfEmpty()`, completando `Closing -> Closed` y persistiendo cuando `ActiveCustomerCount == 0` (respetando la guarda `awaitingWaitingDinersRestore` al arrancar).
- **Estado**: OK (sin bugs).

### 1.3 Resumen de fin de día (ventas, pedidos servidos y espera promedio sin doble conteo)
- `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:500-516`: muestra el panel inferior al observar transición `Open/Closing -> Closed`, y lo oculta al reabrir (`Open`).
- `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs:195-242`: `CustomersServed` solo cuenta `OnCustomerServed` con `satisfied == true`; `Income` solo suma `CoinSource.Venta` y `Tips` solo suma `CoinSource.Propina` (excluyendo `Reembolso` y `VentaMueble`).
- `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:136-148`: `RecordOutcome` deduplica por `outcomeId` mediante `recordedOutcomeIds.Add(outcome.outcomeId)`.
- `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:156-176`: `CloseShiftImmediate` es idempotente (`if (!shiftOpen) return LatestSummary;`) y calcula `servedOrders`, `abandonedOrders`, `averageWaitSeconds` y reseñas (máximo 3).
- `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:51-82`: `GetCurrentSummarySnapshot()` entrega una instantánea consistente mientras `ScheduleClose` espera `WaitForEndOfFrame()`, y `OnSummaryReady` actualiza `DaySummaryUI` al finalizar el frame.
- **Estado**: OK (sin bugs).

### 1.4 Apertura y cierre repetidos sin duplicar suscripciones ni contadores
- `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs:54-71, 85-95`: `Initialize()` desuscribe (`-=`) antes de suscribir (`+=`) todos los eventos estáticos, y `AttachOperatingManager` es idempotente. `HandleOperatingPhaseChanged` (`253-270`) ejecuta `Reset()` en `Open` y `RecordCurrentDayToHistory()` una sola vez por cierre en `Closed`.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:45-52`: `OnEnable` suscribía `GameEvents.OnCustomerLeft += HandleCustomerLeft;` sin `-=` preventivo previo.
- `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:94-103`: `OnEnable` suscribía `OrderBoardService.OnOrderFinalized` y `SceneManager.sceneLoaded` sin `-=` preventivo previo. `AttachOperatingManager` (`222-233`) ya verifica `ReferenceEquals(operatingManager, current)`.
- **Estado**: Endurecido con `-=` preventivo antes de `+=` en `RestaurantOperatingManager.OnEnable` y `ShiftSummaryService.OnEnable`.

### 1.5 Pausa del juego y congelamiento del reloj del turno
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:800-825`: `Pause()` asigna `Time.timeScale = 0f` y `ReleasePause()` restaura `Time.timeScale = 1f`.
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs:95-105`: `Update()` retorna si `isClockPaused` es `true`, y acumula `minuteTimer += Time.deltaTime`, por lo que con `Time.timeScale = 0f` el reloj queda completamente congelado.
- **Estado**: OK (sin bugs).

### 1.6 Avance con `Time.timeScale` y reanudación desde segundo plano en Android
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs:95-115`: avanza proporcionalmente a `Time.deltaTime` (sin usar `DateTimeOffset.UtcNow` ni `Time.realtimeSinceStartup` para compensar tiempo en segundo plano), por lo que al volver de segundo plano en Android no salta horas. *(Nota informativa fuera de alcance: en `WorldClockManager.cs:100` se usa `if` en lugar de `while`, limitando el avance a 1 minuto de juego por frame bajo escalas extremas).*
- `Assets/_Projet/Scripts/Save/SaveManager.cs:362-379`: `OnApplicationPause` guarda al pausar y reinicia `kitchenPauseTimestamp = 0` al reanudar sin avanzar el reloj ni disparar cierres.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:107-121, 193-208`: las guardas `if (State == Closed) return;` e `if (State == phase) return;` impiden duplicar el cierre o la persistencia tras volver de segundo plano.
- **Estado**: OK (sin bugs).

## 2. Correcciones Aplicadas

1. `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`: agregado `GameEvents.OnCustomerLeft -= HandleCustomerLeft;` antes de `+=` en `OnEnable()` para garantizar idempotencia ante re-habilitaciones.
2. `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs`: agregado `-=` preventivo antes de `+=` para `OrderBoardService.OnOrderFinalized` y `SceneManager.sceneLoaded` en `OnEnable()`.
3. `Assets/_Projet/Scripts/Core/Editor/RevTurnoDiaEditModeTests.cs` (NUEVO): 5 pruebas EditMode (`[Category("VDC_REV_TURNO_DIA")]`) cubriendo apertura/cierre repetido, transición `Closing -> Closed` con clientes activos, deduplicación en `ShiftSummaryService`, congelamiento de `WorldClockManager` en pausa/`Time.timeScale = 0` e idempotencia de `OnEnable`.

## 3. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity).
- **Compilación Roslyn (`dotnet csc.dll` con `Temp/RevCruzado1222/Assembly-CSharp*.rsp`)**: `PASS` (`ExitCodes: Runtime=0 Editor=0`).
