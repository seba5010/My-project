# QA_JORNADA_COMPLETA — Auditoría del ciclo completo de jornada en `02_Restaurant`

Fecha: 2026-12-24
Alcance: Auditoría estática de código y suite EditMode para el ciclo completo de servicio en `02_Restaurant` (sin ejecutar Unity ni modificar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas ni fórmulas de economía).

## 1. Resumen ejecutivo

Se auditó el flujo completo de una jornada en el restaurante:
1. Apertura del local (`RestaurantOperatingManager.OpenRestaurant`) y reinicio contable (`EconomyManager.ResetAccounting`, `DayStatsTracker.Reset`).
2. Llegada de comensales (`CustomerManager`) y cumplimiento del límite de 2 clientes simultáneos en niveles 1 y 2.
3. Registro y seguimiento de pedidos (`Table.RegisterDinerOrder`, `OrderBoardService`, `OrderBoardUI`).
4. Cocción y liberación de tareas en estación (`CookingStation`, `KitchenActor`).
5. Entrega en mostrador (`DeliveryCounter`) y servicio en mesa (`Table.FulfillDinerOrder`, `CustomerController.ReceiveDishFrom`).
6. Pago, propinas y desglose contable (`CustomerController.TryPayForMeal`, `EconomyManager.RecordServiceIncome`).
7. Salida del cliente, cierre del local y resumen de jornada (`RestaurantOperatingManager.TickClosing`, `CompleteCloseIfEmpty`, `ShiftSummaryService`, `DayStatsTracker`, `DaySummaryUI`).

**Conclusión de auditoría:** No se detectaron bugs activos que produzcan estados huérfanos en el ciclo auditado; los flujos analizados ya cuentan con guardas explícitas para liberar reservas, limpiar comandas, desocupar mesas/sillas y cuadrar estadísticas. No se modificó código de producción. Se agregaron pruebas EditMode de regresión en `Assets/_Projet/Scripts/Core/Editor/JornadaCompletaEditModeTests.cs`.

---

## 2. Hallazgos por etapa y verificación de estados huérfanos

### 2.1 Apertura del local (`RestaurantOperatingManager`)
- `OpenRestaurant()` (`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`) transiciona `Closed -> Opening -> Open`, invoca `EconomyManager.Instance?.ResetAccounting()` y publica `OnOperatingStateChanged` / `OnOperatingPhaseChanged`.
- `DayStatsTracker.HandleOperatingPhaseChanged` (`Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`) reinicia los contadores del día únicamente en la transición real `Opening -> Open`, evitando borrar el día en curso si la escena se recarga con el local ya abierto.

### 2.2 Llegada de clientes y tope en niveles 1 y 2 (`CustomerManager`)
- `CustomerManager.SpawnLimit` (`Assets/_Projet/Scripts/Managers/CustomerManager.cs`) evalúa `ProgressionManager.Instance?.CurrentLevel ?? 1` y devuelve `level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers`.
- `CanAdmitCustomers(int count)` verifica `RestaurantOperatingManager.Instance.IsOpen`, `count <= SpawnLimit - ActiveCustomerCount` y disponibilidad de mesas (`HasAvailableTables()` o `HasAvailableTableForParty(count)`), bloqueando tanto el 3er cliente individual como un grupo de 2 cuando ya hay 1 cliente activo en niveles 1 y 2.

### 2.3 Pedidos y tablero (`Table`, `OrderBoardService`, `OrderBoardUI`)
- **Pedidos de clientes ya idos:** `OrderBoardService.OnCustomerLeftHandler` (`Assets/_Projet/Scripts/UI/OrderBoardService.cs`) elimina del diccionario `_activeOrders` las entradas cuyo `customer` y `customerSessionId` coincidan, limpia `_readyDishes`, marca `OrderState.Cancelled` y emite `OnOrderFinalized` y `OnOrdersChanged`. Adicionalmente, `GetActiveOrders()` filtra órdenes cuyo ticket en mesa no exista o tenga `isServed == true`.
- `OrderBoardUI.RefreshAllCards()` (`Assets/_Projet/Scripts/UI/OrderBoardUI.cs`) compara cada 0.25 s la lista de `OrderBoardService.Instance.GetActiveOrders()` contra `_activeCards` (cantidad, `orderId`, `state`, `finishedDishSprite`) y reconstruye el listado si hay diferencias.

### 2.4 Cocción y mostrador (`CookingStation`, `KitchenActor`, `DeliveryCounter`)
- **Estaciones ocupadas sin tarea:** `CookingStation.ReleaseTask(KitchenActor)` (`Assets/_Projet/Scripts/Cooking/CookingStation.cs`) limpia `TaskOwner` e `IsPreparingAtStation`, y si la estación estaba en `StationState.Preparing` ejecuta `ResetStation()` devolviéndola a `Idle`. `CookingStation.OnDisable()` cancela la tarea del `TaskOwner` si existe. `KitchenActor.FinishTask()` (`Assets/_Projet/Scripts/Cooking/KitchenActor.cs`) libera `station.ReleaseTask(this)`, `appliance.ReleaseTask(this)` y `reservedCounter.ReleaseKitchenSlot(this)`.
- `DeliveryCounter.PlaceDish` (`Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`) limpia `targetCustomer`, `targetTable`, `targetDinerOrder` e `isReserved` al depositar un plato. `StoreUnclaimedDishesForRecipe` preserva platos excedentes cuando una comanda caduca sin dejar referencias colgadas.

### 2.5 Pago, propinas y cuadre de estadísticas (`EconomyManager`, `DayStatsTracker`, `DaySummaryUI`)
- En `CustomerController.TryPayForMeal` (`Assets/_Projet/Scripts/Customers/CustomerController.cs`), se calcula:
  - `baseDish = payAmount`
  - `regularTip = tip - musicTip`
  - `musTip = musicTip`
  - `otherBonus = totalGold - (baseDish + regularTip + musTip)`
  de modo que `baseDish + regularTip + musTip + otherBonus == totalGold`.
- `EconomyManager.RecordServiceIncome` (`Assets/_Projet/Scripts/Economy/EconomyManager.cs`) acredita la suma exacta en `coins`, acumula `totalDishSales`, `totalRegularTips`, `totalMusicTips` y `totalOtherBonuses`, y emite `OnCoinsEarned` con `CoinSource.Venta`, `CoinSource.Propina` y `CoinSource.Otro`.
- `DayStatsTracker` suma `CoinSource.Venta` en `Income` y `CoinSource.Propina` en `Tips`. `DaySummaryUI.RefreshContent()` (`Assets/_Projet/Scripts/UI/DaySummaryUI.cs`) muestra `Income`, `Tips`, `EconomyManager.TotalMusicTips`, `EconomyManager.TotalOtherBonuses` y `PurchaseExpenses`, cuadrando exactamente con el oro ganado por servicio.

### 2.6 Salida de clientes, cierre y reservas del ayudante (`RestaurantOperatingManager`, `WorkerController`, `CustomerController`)
- **Clientes sentados tras el cierre:** `RestaurantOperatingManager.TickClosing` (`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`) acumula `closingMinutes`; al cumplirse llama `WorkerManager.Instance?.ReleaseAllWorkerReservations()` y `customer.RequestClosingExit()` sobre los clientes activos. Tras `exitGraceSeconds` fuerza `customer.FinishDeparture()`. Cuando `ActiveCustomerCount == 0`, `CompleteCloseIfEmpty()` pasa a `RestaurantOperatingState.Closed`.
- **Mesas reservadas sin cliente / sillas ocupadas:** `CustomerController.RequestClosingExit()` detiene corrutinas (y las de `partyController` si aplica), cobra si estaba en `Eating`/`Paying`, cancela la orden en `OrderBoardService`, libera mesa/silla en `ReleaseSeatAndMeal()` (`MarkDirty()` si comió, `CancelCustomerReservation()` si no) y desvincula `assignedTable` y `assignedChair`. `CustomerController.OnReturnToPool()` refuerza la limpieza.
- **Ayudante con reservas colgadas:** `WorkerController.ReleaseReservations()` (`Assets/_Projet/Scripts/Workers/WorkerController.cs`) detiene `activeTaskRoutine`, libera `currentlyReservedDish`, `currentlyReservedDinerOrder`, `currentlyReservedDeliveryTable`, `ReleaseTableReservation()` (`isCleaningReserved`, `isOrderTakingReserved`) y llama `kitchenActor.CancelTask()`.

---

## 3. Pruebas EditMode agregadas

Archivo creado: `Assets/_Projet/Scripts/Core/Editor/JornadaCompletaEditModeTests.cs`

Usa `MockSaveManager`, reflexión sobre campos estáticos reales (`EconomyManager._instance`, `GridManager`/`BuildManager`/`CustomerManager` `<Instance>k__BackingField`, `PhoneUIController.active`), invocación manual de `Awake`/`OnEnable`/`Start`, y restauración completa en `TearDown` con `try`/`finally`:
1. `JornadaCompleta_AperturaLlegadaPedidoCoccionEntregaPagoSalidaCierreYResumen`: verifica el ciclo de extremo a extremo desde `OpenRestaurant()` hasta `DaySummaryUI.IsVisible`.
2. `CierreConClientesYAyudante_SinEstadosHuerfanos`: verifica que `TickClosing` libere reservas del ayudante (`WorkerController`), estación (`CookingStation`), tablero (`OrderBoardService`), mesa y silla (`Table`, `Chair`) y cierre el local.
3. `Nivel1y2_LimiteMaximoDosClientesSimultaneos`: verifica el tope de 2 clientes simultáneos en niveles 1 y 2 y su levantamiento en nivel 3.
4. `EstadisticasDelDia_CuadranConOroGanadoYPropinas`: verifica cuadre exacto entre `EconomyManager`, `DayStatsTracker` y `DaySummaryUI`.

---

## 4. Verificación de compilación

Se ejecutó `python Reports/Dispatch/precompila.py` con resultado observado:
- `Assembly-CSharp: 0 errores`
- `Assembly-CSharp-Editor: 0 errores`
- `Jugador-PC: 0 errores`
- `Jugador-Android: 0 errores`

(Las pruebas NUnit EditMode no se ejecutaron en Unity por restricción explícita de no ejecutar Unity).
