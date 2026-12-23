# QA_MOSTRADOR_ENTREGA

## Alcance
- Revisión de código (sin ejecutar Unity) de `DeliveryCounter`, `KitchenActor`, `WorkerController`, `CookingStation` y flujos relacionados de entrega.
- Restricciones respetadas: no tocar `SaveManager`, `RecipeManager`, `CustomerManager`, `BuildManager`, ni `Assets/_Projet/Scripts/UI`; sin cambios en `CustomerController`; sin cambios de precios/tiempos/fórmulas; sin git/arte/escenas.

## Hallazgos verificados

### 1) Mostrador lleno y estación termina otro plato
- **Verificado en código:** `CookingStation` finaliza la cocción en `OnCookingFinished/RestoreReadyDish` y deja el plato como `finishedDish` en estado `DishReady` sobre la estación; no lo inserta en el mostrador.
- **Recogida:** `KitchenActor.TryRequestCollect` reserva slot de mostrador antes de retirar (`TryReserveKitchenSlot` + `ReservePickup`). Si no hay espacio, falla con mensaje y no mueve el plato.
- **Depósito:** `DeliveryCounter.DepositKitchenDish` solo deposita con reserva válida; si `AddDish` falla usa `PlaceDish` como fallback seguro (evita pérdida por desborde de carrera). `ForceAddOverflowDish` mantiene el plato visible en búfer de desborde seguro.
- **Conclusión:** no se observó bug claro de pérdida/duplicación por mostrador lleno en este flujo. No se cambió fórmula/tiempo.

### 2) Dos clientes piden la misma receta (cliente correcto / más antiguo)
- **Verificado:** `KitchenActor.TryFindReadyOrder` selecciona una orden pendiente concreta (`isServed==false`, `!isDeliveryReserved`, cliente activo `WaitingForFood`, receta coincide) y reserva orden+plato antes de caminar.
- **Verificado:** `WorkerController.FindMatchingOrderAndDish` selecciona por prioridad (`WorkerOrderPriority`) entre órdenes accionables con plato coincidente no reservado.
- **Entrega:** ambos flujos validan receta/cliente/mesa antes de entregar; `CustomerController.ReceiveDishFrom` y `Table.PlaceDish/FulfillDinerOrder` rechazan receta no coincidente.
- **Conclusión:** no se encontró evidencia de entrega a cliente incorrecto en el código revisado. La selección es por orden válida/prioridad (compatible con "correcto o más antiguo").

### 3) Cliente se va por paciencia con plato en mostrador o en manos del ayudante
- **Mostrador (sin reserva):** `CustomerController` (no modificado) elimina la orden y llama `DeliveryCounter.StoreUnclaimedDishesForRecipe`; `GetSurplusDishes` conserva platos necesarios para otros pedidos pendientes de la misma receta y solo almacena excedentes no reservados.
- **Riesgo detectado (claro):** platos reservados por un delivery eran omitidos por el guardado de excedentes. Si el pedido se abandonaba antes del pickup, al liberar la reserva el plato podía quedar ocupando hueco sin quedar claramente gestionado.
- **Fix mínimo aplicado:**
  - `WorkerController.ReleaseReservations`: si la orden reservada quedó inválida/abandonada y el plato reservado sigue en mostrador, libera reserva y, solo si la receta ya no es necesaria para otra comanda activa, intenta conservarlo en frío; si sigue siendo necesario, queda disponible (no reservado).
  - `KitchenActor.RecoverOrphanServingDish`: mismo criterio de no robar plato necesario por otra comanda activa; si no se puede conservar y sigue en manos, se devuelve al mostrador.
  - `DeliveryCounter.IsRecipeStillNeeded` (método público nuevo, no cambio de firma existente) para consultar pedidos pendientes activos.
- **Resultado esperado:** el plato no queda invisible ni bloqueando por reserva huérfana; queda disponible o se conserva en frío según corresponda.

### 4) Jugador y ayudante toman el mismo plato a la vez
- **Verificado:** `TakeNextDish/TakeSpecificDish` rechazan reservados; `TakeReservedDish` solo permite dueño de reserva. `KitchenActor.RequestServeTable` reserva orden+plato síncronamente antes de corrutina; `WorkerController` reserva síncronamente antes de iniciar tarea.
- **Conclusión:** no se encontró carrera clara en hilo principal de Unity; la reserva evita doble toma.

### 5) Plato equivocado entregado a una mesa
- **Verificado:** validación por `recipeID` en `CustomerController.ReceiveDishFrom`, `Table.PlaceDish/FulfillDinerOrder` y rutinas de servicio de `KitchenActor/WorkerController`.
- **Fix defensivo mínimo:** `DeliveryCounter.PlaceDish` limpia `targetCustomer/targetTable/targetDinerOrder` y `isReserved` al volver al mostrador para evitar metadatos obsoletos de entregas anteriores.

## Cambios realizados (solo archivos permitidos)
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`
  - Limpiar metadata de destino/reserva al colocar plato en mostrador.
  - Nuevo `IsRecipeStillNeeded(RecipeSO)` (consulta; sin cambio de firmas existentes).
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`
  - Recuperación de plato huérfano: no conservar en frío si otra comanda activa necesita la misma receta.
- `Assets/_Projet/Scripts/Workers/WorkerController.cs`
  - Liberación de reserva en pedido abandonado: evita reserva huérfana bloqueando hueco.
  - `TryPreserveCarriedDish`: no conservar en frío si otra comanda activa necesita la receta.
- `Assets/_Projet/Scripts/Core/Editor/DeliveryCounterServingSafetyEditModeTests.cs` (nuevo)
  - Regresiones EditMode para metadata al volver al mostrador, reserva de pickup, abandono con reserva en mostrador, abandono con plato en manos del ayudante, selección de plato no reservado y no-robo de plato necesario por otro pedido.

## No realizado / fuera de alcance
- No se ejecutó Unity ni EditMode tests (entorno no ejecutado por instrucción).
- No se modificaron `SaveManager`, `RecipeManager`, `CustomerManager`, `BuildManager`, `CustomerController`, UI, arte, escenas ni QuestSO.
- No se cambiaron firmas existentes (solo se añadió método público nuevo en `DeliveryCounter`).

## Riesgos / pendientes
- No pude validar en runtime Unity los casos de integración completa (timing de corrutinas, animaciones, UI de mesón). Los tests agregados cubren la lógica de reserva/mostrador/abandono en EditMode.
- `Table.PlaceDish` acepta platos cuando no hay `pendingDinerOrders` (camino legacy); no lo modifiqué por riesgo de romper tests/flujo existente y porque la validación principal está en `CustomerController.ReceiveDishFrom`. Si se desea endurecer, requiere revisar tests de mesa existentes.
- Hay otros agentes editando en paralelo: no toqué archivos fuera de los listados.
