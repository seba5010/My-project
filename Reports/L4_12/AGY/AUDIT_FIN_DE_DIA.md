# Auditoría — Fin de turno / día (L4-12)

**Alcance (solo lectura, sin ejecutar Unity):** `ShiftSummaryService`, cierre del restaurante (`ABIERTO/CERRADO` en `HUDController` + `RestaurantOperatingManager`), cambio de día en reloj (`WorldClockManager` / `DayPhaseSchedule`), misiones diarias (`dailyQuestIDs`, `dailyStreak` en `QuestManager`) y guardado al cerrar.  
**Fecha de auditoría:** 2026-12-20.  
**Restricción cumplida:** no se modificaron archivos de código, no se ejecutó Unity, no se usaron comandos git destructivos.

---

## Resumen ejecutivo

Se encontraron **8 hallazgos** funcionales. Los más críticos son: (1) pérdida del último pedido en el resumen de turno por carrera de eventos al cerrar, (2) regeneración de misiones diarias del mismo día con posible duplicación del bono de racha cuando el save tiene día diario válido pero `dailyQuestIDs` vacío, y (3) recarga durante cierre (`Closing`) que deja el restaurante en estado `Closed` mientras los comensales restaurados siguen dentro, sin turno/estadísticas activas.

---

## Hallazgos

### 1) El resumen de turno puede perder el último pedido abandonado/servido al cerrar
- **Severidad:** Alta
- **Archivo/líneas:** `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:91-148`, `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:117-126`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:189-216,413-432`, `Assets/_Projet/Scripts/Core/GameEvents.cs:159-163`
- **Evidencia:**
  - `ShiftSummaryService` cierra el turno solo cuando recibe `RestaurantOperatingState.Closed` (`CloseShift` pone `shiftOpen = false`) y solo registra outcomes si `shiftOpen` es true (`RecordOutcome`).
  - `RestaurantOperatingManager` se suscribe a `GameEvents.OnCustomerLeft` y, si ya no hay clientes activos, hace `SetOperatingPhase(Closed)`.
  - `OrderBoardService` también se suscribe a `GameEvents.OnCustomerLeft` y recién ahí marca la orden como cancelada y emite `OnOrderFinalized`.
  - `GameEvents` invoca handlers en orden de suscripción (multicast), y tanto `OrderBoardService` como `RestaurantOperatingManager` se suscriben en `OnEnable` (orden no garantizado).
- **Escenario concreto:**
  1. Restaurante en `Closing` con 1 cliente activo y 1 pedido pendiente.
  2. El cliente se va (`OnCustomerLeft`).
  3. Si el handler de `RestaurantOperatingManager` corre antes que el de `OrderBoardService`, el manager pasa a `Closed` y `ShiftSummaryService` cierra el turno.
  4. Después `OrderBoardService` emite el `OrderOutcome` cancelado, pero `ShiftSummaryService.RecordOutcome` lo ignora porque `shiftOpen` ya es `false`.
  5. El resumen queda con `abandonedOrders/servedOrders` incompletos (falta justo el último pedido del cierre).
- **Impacto:** resumen de turno cuenta mal pedidos perdidos/servidos en el caso borde más visible (el cierre real del local).

### 2) `DaySummaryUI` cuenta "Clientes atendidos" solo cuando el cliente quedó satisfecho
- **Severidad:** Media
- **Archivo/líneas:** `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs:200-203`, `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:365-377`, `Assets/_Projet/Scripts/Customers/CustomerController.cs:1510,1778`
- **Evidencia:**
  - `DayStatsTracker.HandleCustomerServed` incrementa `CustomersServed` solo con `if (satisfied) CustomersServed++`.
  - La UI muestra ese valor como `"Clientes atendidos: {customersServed}"`.
  - El juego emite `TriggerCustomerServed(this, false)` (servicio no satisfecho) y `TriggerCustomerServed(this, true)`.
- **Escenario concreto:**
  1. Se atienden 3 clientes: 2 satisfechos y 1 servido pero insatisfecho.
  2. Al cerrar, el resumen muestra `Clientes atendidos: 2`.
- **Impacto:** el contador del resumen diario subreporta clientes atendidos cuando hubo servicios insatisfactorios.

### 3) `ShiftSummaryService` calcula pedidos/espera pero no propinas; además no hay consumidor de UI
- **Severidad:** Media (consistencia/funcionalidad observable)
- **Archivo/líneas:** `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:19-35,105-127,150-176`, `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:14-16,365-391`
- **Evidencia:**
  - `ShiftSummary` solo contiene pedidos servidos/abandonados, espera promedio, recetas y reseñas; no contiene propinas ni ingresos.
  - `ShiftSummaryService` expone `OnSummaryReady/LatestSummary`, pero no hay referencias de UI/consumo fuera del propio servicio y tests (búsqueda de `OnSummaryReady|LatestSummary`).
  - El resumen visible al cerrar (`DaySummaryUI`) muestra ingresos, clientes, propinas, milagros, estrellas, misiones y objetivo de mañana, pero no pedidos servidos/perdidos ni espera.
- **Escenario concreto:**
  1. El jugador cierra el restaurante tras atender/abandonar pedidos.
  2. Se construye un `ShiftSummary` en memoria, pero la UI visible no lo muestra; la UI visible no muestra pedidos perdidos/servidos.
- **Impacto:** hay dos "resúmenes" desacoplados: uno calcula pedidos pero no se presenta; otro se presenta pero no refleja pedidos perdidos/servidos. Esto favorece auditorías/confusión funcional y deja incompleto el resumen pedido por diseño.

### 4) Carga de partida durante cierre (`Closing`) puede dejar clientes dentro con restaurante "Cerrado" y sin tracking de turno
- **Severidad:** Alta
- **Archivo/líneas:** `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:57-76,88-99,144-151`, `Assets/_Projet/Scripts/Save/SaveManager.cs:1009-1069`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs:100-177`
- **Evidencia:**
  - Al cerrar con clientes activos, `CloseRestaurant()` pasa a `Closing` pero `isOpen` se vuelve `false` inmediatamente y `PersistState()` guarda `restaurantOpen=false` + `SaveGame()`.
  - `SaveGame()` guarda `waitingDiners` (comensales en espera) cuando está en restaurante.
  - Al cargar, `RestaurantOperatingManager.Start()` lee `restaurantOpen` del save y define estado como `Closed` si no hay clientes activos en ese momento (`HasActiveCustomers`).
  - `CustomerManager.RestoreWaitingDiners()` restaura comensales en una corrutina (`yield null` + espera de layout), después del `Start()`.
- **Escenario concreto:**
  1. Jugador pulsa cerrar con clientes aún comiendo/esperando (estado `Closing`).
  2. Se guarda `restaurantOpen=false` y se guardan `waitingDiners`.
  3. El jugador sale/carga partida.
  4. `RestaurantOperatingManager` arranca como `Closed` porque aún no se restauraron clientes.
  5. `CustomerManager` restaura los comensales: quedan dentro del restaurante mientras el estado operativo ya es `Closed`.
- **Impacto:** estado inconsistente (clientes dentro con local ya "cerrado"), turno no reabierto para tracking (`ShiftSummary`/`DayStatsTracker`) y posible pérdida de métricas del resto del servicio.

### 5) Las misiones diarias se regeneran en el mismo día si `dailyQuestIDs` está vacío (y pueden duplicar bono de racha)
- **Severidad:** Alta
- **Archivo/líneas:** `Assets/_Projet/Scripts/Managers/QuestManager.cs:1691-1771,1820-1868`
- **Evidencia:**
  - `EnsureDailyQuestsForDay` solo toma la rama "mismo día ya sorteado" cuando `save.dailyQuestsDay == targetDay && save.dailyQuestIDs.Count > 0`.
  - Si es el mismo día pero `dailyQuestIDs.Count == 0`, cae al flujo de "nuevo día": borra `dailyCompletedQuestIDs`, pone `dailyBonusClaimedToday = false`, reasigna `dailyQuestsDay = targetDay` y sortea nuevas misiones.
  - `TryAdvanceDailyStreak` otorga bono cuando completa las 3 del día y `dailyBonusClaimedToday` es `false`.
- **Escenario concreto:**
  1. El jugador completa 2/3 misiones diarias del día N (o incluso 3/3 y ya cobró bono, si el estado queda inconsistente).
  2. El save queda con `dailyQuestsDay == N` pero `dailyQuestIDs` vacío (corrupción parcial, migración defectuosa o estado inconsistente).
  3. Al cargar/iniciar, `EnsureDailyQuestsForDay(N)` no restaura; regenera 3 nuevas misiones del mismo día y limpia `dailyCompletedQuestIDs` + `dailyBonusClaimedToday`.
  4. El jugador puede volver a completar 3 misiones ese mismo día y recibir otra vez el bono de racha.
- **Impacto:** misiones diarias "renovadas" el mismo día y riesgo de duplicación de recompensa de racha.

### 6) La renovación diaria depende de `OnNewDay`; si el reloj no avanza, no hay rollover de misiones
- **Severidad:** Media
- **Archivo/líneas:** `Assets/_Projet/Scripts/Managers/WorldClockManager.cs:96-121`, `Assets/_Projet/Scripts/Managers/QuestManager.cs:1773-1777,1804-1818`, `Assets/_Projet/Scripts/Save/SaveData.cs:277-287,355-360`
- **Evidencia:**
  - `WorldClockManager.AdvanceGameMinute()` solo dispara `GameEvents.TriggerNewDay(currentDay)` cuando cruza medianoche en `Update()`.
  - `QuestManager` solo renueva por `HandleNewDay` (suscrito a `OnNewDay`) o por carga/inicio (`EnsureDailyQuestsForCurrentDay`).
  - No hay reconciliación por "fecha de juego" al abrir el juego si el día cambió en datos pero no se disparó el evento.
- **Escenario concreto:**
  1. El jugador termina el día con reloj pausado (`isClockPaused=true`) o la sesión no avanza minutos.
  2. El `gameDay/currentDay` ya es el siguiente por carga/migración/manual sync, pero no se emite `OnNewDay`.
  3. Si `dailyQuestsDay` ya coincide con ese día (o quedó fijado), no hay regeneración por evento.
- **Impacto:** riesgo de misiones diarias que no se renuevan en sesiones donde el reloj está pausado/no avanza (depende del flujo real de pausa).

### 7) `DayStatsTracker` puede quedar "no inicializado" para eventos aunque se enlace el `RestaurantOperatingManager`
- **Severidad:** Media
- **Archivo/líneas:** `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs:62-75,89-110`
- **Evidencia:**
  - `Initialize()` hace `AttachOperatingManager(RestaurantOperatingManager.Instance)` **antes** de comprobar `initialized`.
  - Si `initialized` ya era `true`, retorna sin suscribirse a `OnCustomerServed`, `OnQuestProgressMade`, `OnCoinsEarned`, `OnMiracleActivated`.
  - `AttachOperatingManager` sí puede volver a enlazar un manager nuevo.
- **Escenario concreto:**
  1. Ocurre una recarga/reinicio parcial donde los eventos estáticos quedaron desuscritos pero el flag `initialized` sigue en `true` (o se reutiliza estado estático entre pruebas/escenas).
  2. Se llama `Initialize()` para reenganchar el manager.
  3. El manager queda enlazado, pero los contadores de ingresos/clientes/propinas/misiones/milagros no reciben eventos.
- **Impacto:** resumen del día puede mostrar ceros o valores incompletos aunque el cierre/operación funcione.

### 8) Guardado al cerrar: se guarda al entrar en `Closing`, pero no al pasar a `Closed` (cierre completo)
- **Severidad:** Baja
- **Archivo/líneas:** `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:88-99,122-151`, `Assets/_Projet/Scripts/Save/SaveManager.cs:1009-1145`
- **Evidencia:**
  - `CloseRestaurant()` cambia a `Closing` (o `Closed` si no hay clientes) y `PersistState()` guarda (`SaveGame()`) cuando cambia la admisión (`isOpen` pasa a `false`).
  - Cuando luego `CompleteCloseIfEmpty()` transiciona de `Closing` a `Closed`, `isOpen` ya era `false`; `admissionChanged` es `false` y no se vuelve a guardar.
  - Los cambios ocurridos durante `Closing` (pagos, propinas, platos, limpieza) quedan sujetos a autosave/dirty flags, no a un guardado inmediato de "cierre completo".
- **Escenario concreto:**
  1. Jugador cierra con clientes dentro: se guarda inmediatamente (estado `restaurantOpen=false`).
  2. Durante el vaciado final se cobran propinas/ventas y se limpian mesas.
  3. El local pasa a `Closed` al irse el último cliente, pero no hay un segundo `SaveGame()` explícito en esa transición.
- **Impacto:** no es "no guarda al cerrar", pero sí hay ventana sin guardado inmediato al cierre total; un crash/salida forzada justo tras el último cliente puede perder el tramo final del turno.

---

## Comprobaciones realizadas (sin bugs concluyentes)

- **Apertura/cierre HUD:** `HUDController` refleja `ABIERTO/ABRIENDO/CERRANDO/CERRADO` desde `RestaurantOperatingState` y reintenta bind si el manager aparece tarde (`HUDController.cs:296-306,551-591`).
- **No admisión de clientes al cerrar:** `CustomerManager.SpawnLoop()` solo instancia si `RestaurantOperatingManager.IsOpen` es true (y con rampa inicial), por lo que no deberían entrar clientes nuevos durante `Closing/Closed` (`CustomerManager.cs:288-324`).
- **Rollover de día en reloj:** `WorldClockManager` incrementa día una sola vez al cruzar 1440 min y emite `OnNewDay` una vez por cruce (`WorldClockManager.cs:107-121`).
- **Dedupe de outcomes en ShiftSummary:** evita doble conteo por `outcomeId` (`ShiftSummaryService.cs:91-104`).
- **Save en cierre (inicio de cierre):** sí existe `SaveGame()` en `PersistState()` cuando cambia el estado abierto/cerrado (`RestaurantOperatingManager.cs:128-151`).

---

## Recomendaciones de verificación (solo pruebas, no aplicadas)

1. Test de orden de eventos: `OnCustomerLeft` debe finalizar outcome antes de cerrar turno/resumen (o `ShiftSummary` debe drenar outcomes pendientes al cerrar).
2. Test de carga en `Closing`: restaurar `waitingDiners` con `restaurantOpen=false` debe reconstituir `Closing`/turno activo o forzar salida segura consistente.
3. Test de `EnsureDailyQuestsForDay` con `dailyQuestsDay==targetDay` y `dailyQuestIDs` vacío: no debe limpiar progreso/bono ni regenerar quests del mismo día.
4. Test de `DayStatsTracker`: `Initialize()` tras reinicio parcial debe re-suscribir contadores de eventos.
5. Definir semántica de "Clientes atendidos" (satisfechos vs servidos totales) y alinear UI/contador.

## Nota de cobertura

Auditoría estática de código. No se ejecutaron tests ni Unity PlayMode/EditMode (restricción del pedido). No se modificó ningún archivo fuera de este informe.