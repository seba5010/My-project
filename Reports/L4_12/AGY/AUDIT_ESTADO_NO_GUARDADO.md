# AUDIT_ESTADO_NO_GUARDADO

**Auditoría de estado de gameplay perdido al recargar partida — Villa del Chef (Savegame)**
**Tipo:** Reporte únicamente (sin edición de código, sin cambios a `SaveData.cs`, sin git).
**Ubicación del reporte:** `Reports/L4_12/AGY/AUDIT_ESTADO_NO_GUARDADO.md` (raíz del proyecto, fuera de `Assets/`)

---

## 1. Alcance y restricciones

- **Objetivo:** Identificar qué estado de gameplay se pierde / no se restaura al recargar una partida guardada, para calificar gravedad. Solo reporte; ninguna modificación de código.
- **Archivos examinados:**
  - `Assets/_Projet/Scripts/Save/SaveData.cs` (623 líneas, leído completo)
  - `Assets/_Projet/Scripts/Save/SaveManager.cs` (1414 líneas, leído completo, incl. `SaveGame`, `LoadOrCreateData`, migraciones v8→v16, backup/restore)
  - `Assets/_Projet/Scripts/Restaurant/Table.cs` (mesas, `pendingDinerOrders`, reservas, servidos en ranuras)
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs` (`PopulateWaitingDiners`, `RestoreWaitingDiners`)
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs` (`paymentCommitted`, flujo de pago)
  - `Assets/_Projet/Scripts/Workers/WorkerController.cs` (liberación de reservas del ayudante)
- **Restricciones AGENTS.md:** no ejecutar Unity, no editar código, no git, no instalar paquetes, no tocar escenas/QuestSO/fórmulas de precios-tiempo. El único cambio de filesystem permitido es este archivo de reporte.

---

## 2. Resumen ejecutivo

El sistema de guardado (`SaveManager` + `SaveData`) persiste correctamente la economía global (monedas, XP, nivel, reputación, inventario), las parcelas/cultivos, el mobiliario colocado, las estaciones de cocción (con marcas de tiempo), los platos en mostrador, las misiones activas, el reloj del día y el estado abierto/cerrado del restaurante.

Sin embargo, hay **cuatro áreas críticas sin persistencia** que se pierden al recargar:

1. **Órdenes de mesa pendientes (`pendingDinerOrders`)** — comandas tomadas pero aún no servidas.
2. **Reservas de mesa (`isReserved` / `currentParty` / `tableState = Reserved`)**.
3. **Cobros pendientes por mesa (por cobrar / cuenta)** — no hay campo de monto adeudado por mesa.
4. **Estado activo de tareas del ayudante** (tarea en curso, estación reservada, cancelación pendiente).

Además, no hay una **propina independiente pendiente** fuera del plato (solo `dressingTipBonus` dentro de cada plato).

Esto puede traducirse en **pérdida directa de dinero** (cobros pendientes y propinas), **comensales atrapados esperando comida que nunca llega** (paciencia agotada, reputación baja) y **mesas bloqueadas o disponibles por error** (reservas perdidas).

---

## 3. Tabla de contraste: estado live vs. SaveData

| # | Ítem auditado | Estado live (runtime) | Contraparte en SaveData | ¿Se guarda? | Qué se pierde al recargar | ¿Pierde dinero / ingredientes? | Severidad |
|---|---------------|----------------------|------------------------|-------------|---------------------------|-------------------------------|-----------|
| 1 | Órdenes de mesa pendientes (comandas) | `Table.pendingDinerOrders` (`List<DinerOrderInfo>`: customer, recipe, isServed, isDeliveryReserved, deliveredDish, episodeOrderId) | Ninguna. `waitingDiners` guarda solo un `recipeID` por comensal; `tableServings` guarda platos ya servidos en ranuras | **NO** | Las comandas abiertas se borran. El comensal restaurado (`waitingDiners`) se queda sin orden: espera comida que nunca llega, su paciencia se agota y se va molesto; la venta y la propina asociada se pierden | Sí (venta + propina) | **High** |
| 2 | Reservas de mesa | `Table.isReserved`, `currentParty`, `tableState = Reserved`, `isCleaningReserved`, `isOrderTakingReserved` | `TableServingSaveEntry` solo tiene: `tableInstanceID`, `gridX/Y`, `isDirty`, `slots`. Sin bandera de reserva, sin partido, sin monto adeudado | **NO** | Las mesas reservadas quedan disponibles al recargar: se pierde el estado de reserva, riesgo de doble asignación y el grupo reservado puede no ser sentado | No directo | **Medium** |
| 3 | Cobros pendientes por mesa (por cobrar) | `CustomerController.paymentCommitted` (bool runtime-only, no persistido). No hay campo de monto adeudado por mesa en ningún lado | Ninguno. `coins` es billetera global solamente. No existe `amountDue`/`bill`/`receivable` por mesa | **NO** | Cualquier moneda que un comensal sentado debiera pagar y aún no haya pagado se pierde al recargar | Sí (dinero directo) | **High** |
| 4 | Tarea activa del ayudante (WorkerController / KitchenActor) | Tarea en curso, estación/electrodoméstico reservado, mesa asignada a limpieza o toma de orden, cancelación pendiente (`ReleaseReservations` limpia reservas al salir) | `workerPolicies` y `workerBlockReasons` sí (Fase 8). `KitchenActor.carry` se sincroniza al guardar. Estado de tarea intermedio no mapeado claramente | **PARCIAL** | El ayudante puede quedar con tarea huérfana o mesa/estación bloqueada permanentemente; estado de autonomía intermedio se pierde | Indirecto (eficiencia) | **Medium** |
| 5 | Propina pendiente (standalone) | `dressingTipBonus` dentro de cada plato; propina suelta no identificada | `dressingTipBonus` dentro de `ReadyDishSaveEntry` (sí se guarda por plato). Propina independiente pendiente: ninguna | **PARCIAL** | Una propina pendiente sin asignar a un plato concreto se pierde | Sí (monto pequeño) | **Low–Medium** |
| 6 | Platos en mostrador de entrega | `DeliveryCounter.dishes` / platos llevados por cocina | `deliveryCounterDishes`, `kitchenCarriedDishes` (`ReadyDishSaveEntry`: recipeID, dressingTipBonus, heatLevel, preservationState, timestamps) | **SÍ** | Ninguno — restaurado al recargar | No | Ninguna |
| 7 | Estaciones de cocción | `activeCookingStations`, `applianceJobs`, `craftingStations` | `CookingStationSaveEntry` (start/finish timestamp, isCooking, isReadyToCollect, isBurnt, readyDish); reloj sincronizado antes de serializar | **SÍ** | Ninguno — cocciones en curso reanudan por timestamp; si terminaron fuera de línea, plato listo o quemado | No | Baja |
| 8 | Misiones activas | Quest manager diario, campaña, objetivos | `quests`, `dailyQuestIDs`, `dailyCompletedQuestIDs`, `campaignObjectives`, `pinnedQuestID` | **SÍ** | Ninguno | No | Ninguna |
| 9 | Reloj del día | `gameTimeMinutes`, `gameDay`, `dayTimeSeconds`, `currentDay`, `worldClockInitialized` | Mismos campos en SaveData; `OfflineSecondsElapsed` limitado a 8 h | **SÍ** | Si la ausencia supera 8 h, la producción offline adicional se descarta | No (más allá del tope de 8 h) | Baja |
| 10 | Estado abierto/cerrado | `restaurantOpen` | `restaurantOpen` | **SÍ** | Ninguno | No | Ninguna |
| 11 | Comensales sentados / grupos | `CustomerManager.activeCustomers`, mesa `currentCustomer`/`currentParty` | `waitingDiners` (`WaitingDinerSaveEntry`: tableX/Y, chairX/Y, characterID, customerID, recipeID, episodeOrderID, episodeStoryID, patience, maxPatience, musicSeconds, manualBonus, worker) | **SÍ** (el comensal) | El comensal se restaura en mesa/silla, pero sus órdenes pendientes NO (ver ítem 1) | Indirecto vía ítem 1 | Baja (el comensal); High el efecto del ítem 1 |

> Nota: los platos ya servidos sobre las ranuras de mesa (`TableSlotSaveEntry.slots`: `servingState`, `recipeID`, `heatLevel`, `appliedDressingID`) y la suciedad de mesa (`isDirty`) **sí** se guardan y restauran (`Table.PopulateAllTablesSaveData` / `RestoreAllTablesFromSave`).

---

## 4. Detal de los ítems críticos (no guardados)

### 4.1. Órdenes de mesa pendientes — `pendingDinerOrders` (High)
**Live:** `Table.pendingDinerOrders` es una `List<DinerOrderInfo>` con, por comensal: `customer`, `recipe`, `isServed`, `isDeliveryReserved`, `deliveredDish` y `episodeOrderId`. Es la fuente de verdad de qué pidió cada cliente y si ya le llegó el plato.

**SaveData:** no existe campo equivalente. `waitingDiners` solo captura un único `recipeID` por comensal sentado (más paciencia y bonos), y `tableServings` solo captura lo que ya está físicamente servido en las ranuras de la mesa.

**Consecuencia al recargar:** las comandas tomadas pero aún no entregadas desaparecen. El comensal se restaura sentado (con su paciencia), pero sin orden asociada → permanece esperando comida que nunca llega, su paciencia se agota y abandona el restaurante insatisfecho. Se pierde la venta y la propina de esa comanda.

### 4.2. Reservas de mesa — `isReserved` / `currentParty` (Medium)
**Live:** `Table.isReserved`, `currentParty`, `tableState = Reserved`, además de `isCleaningReserved` y `isOrderTakingReserved` (limpiados por `WorkerController.ReleaseReservations()`).

**SaveData:** `TableServingSaveEntry` no tiene bandera de reserva, ni partido, ni monto adeudado. Solo `isDirty` y las ranuras (`slots`).

**Consecuencia al recargar:** una mesa reservada queda disponible. Se pierde la intención de reserva y puede producirse doble asignación o que el grupo reservado no sea atendido en su mesa.

### 4.3. Cobros pendientes por mesa — por cobrar (High)
**Live:** no hay campo de monto adeudado por mesa en ningún script. `CustomerController.paymentCommitted` es un `bool` puramente de runtime (establecido en false/true durante el flujo de pago, nunca persistido). `coins` es la billetera global del jugador.

**SaveData:** no existe `amountDue`, `bill`, `receivable`, `tab` ni campo de cobro pendiente por mesa.

**Consecuencia al recargar:** cualquier moneda que un comensal debiera haber pagado y aún no haya abonado se pierde de forma directa. Es el único ítem que implica **pérdida económica confirmada y cuantificable** sin depender de comportamiento del jugador.

### 4.4. Tarea activa del ayudante (Medium)
**Live:** el ayudante (`WorkerController` / `KitchenActor`) puede estar llevando un plato, reservando una estación de cocción o una mesa para limpieza/toma de orden. Al salir se invoca `ReleaseReservations()` que limpia `isCleaningReserved` e `isOrderTakingReserved` y cancela la tarea del `KitchenActor`.

**SaveData:** `workerPolicies` y `workerBlockReasons` sí se guardan (Fase 8); `KitchenActor.carry` se sincroniza al guardar. Pero el estado de tarea intermedio (qué lleva, qué estación/mesa tiene reservada en ese instante, cancelación pendiente) no está claramente mapeado a un campo de SaveData.

**Consecuencia al recargar:** posible tarea huérfana, ayudante parado o mesa/estación bloqueada permanentemente hasta que el jugador intervenga.

---

## 5. Ítems que SÍ se conservan (sin pérdida)

- Platos en mostrador de entrega y platos llevados (`deliveryCounterDishes`, `kitchenCarriedDishes`).
- Estaciones de cocción en curso con marcas de tiempo (`startTimestampSeconds` / `finishTimestampSeconds`), incluido estado listo/quemado y plato listo asociado.
- Misiones activas, diarias, campaña y objetivo anclado (`quests`, `dailyQuestIDs`, `campaignObjectives`, `pinnedQuestID`).
- Reloj del día (`gameTimeMinutes`, `gameDay`, `dayTimeSeconds`, `currentDay`, `worldClockInitialized`), con progreso offline respetado (cortado a 8 h).
- Estado abierto/cerrado (`restaurantOpen`).
- Comensales sentados y su paciencia (`waitingDiners`), aunque sin sus órdenes pendientes (ver 4.1).
- Platos ya servidos en ranuras de mesa y suciedad de mesa (`tableServings`).

---

## 6. Conclusión y gravedad agregada

El savegame conserva la economía global, el progreso de cocción, misiones, reloj y mobiliario, pero **no conserva el estado transitorio del servicio de mesas**: comandas abiertas, reservas y cobros pendientes por mesa, más el estado intermedio de tareas del ayudante y propinas sueltas.

- **Pérdida directa de dinero:** ítem 3 (cobros pendientes por mesa) y, en menor medida, ítem 5 (propina pendiente).
- **Experiencia de juego rota:** ítem 1 (comensal restaurado sin orden → espera eterna → paciencia agotada → reputación baja) e ítem 2 (reservas perdidas → doble asignación / grupo no sentado).
- **Bloqueo potencial:** ítem 4 (tarea del ayudante huérfana → mesa/estación bloqueada).

**Recomendación (sin modificar código en esta fase):** priorizar la persistencia de (3) cobros pendientes por mesa y (1) comandas abiertas, seguidos de (2) reservas y (4) estado de tarea del ayudante, ya que son los únicos ítems que generan pérdida económica o bloqueos de progreso al recargar.

---

**Fin del reporte.** No se realizó modificación de código, edición a `SaveData.cs`, operación de git ni ejecución de Unity.