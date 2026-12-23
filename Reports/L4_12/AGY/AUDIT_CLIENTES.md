# Auditoria de Flujo de Clientes - Villa del Chef

**Fecha**: Mon Dec 21 2026  
**Propósito**: Identificar bugs de jugabilidad en el sistema de clientes, comensales, mesas, sillas y gestión de pedidos.  
**Alcance**: CustomerManager, CustomerController, CustomerPartyController, Table, Chair, OrderBoardService  
**Estado**: Solo lectura - sin modificaciones en archivos de código

---

## Bugs Críticos (Alta Severidad)

### 1. Paciencia que nunca baja [CRÍTICO]
- **Archivo: Línea**: `CustomerController.cs`, método `Update()`, alrededor de línea 367
- **Escenario**: El valor `currentPatience` se inicializa a `maxPatience` en `Setup()` y `OnSpawnFromPool()`/`OnReturnToPool()`, pero **no hay ningún código** en el bucle `Update()` que decremente `currentPatience` con el tiempo. La actualización visual de la barra de paciencia solo ocurre cuando `currentState == CustomerState.WaitingForFood`, pero el valor real nunca disminuye. Los clientes tendrían paciencia infinita a menos que sistemas externos (como ReactToMusicTrack que la aumenta en 15%) la modifiquen.
- **Impacto**: Los clientes nunca se vuelven impacientes ni se van por_timeout de paciencia. El equilibrio de gameplay se rompe completamente - los comensales se quedan eternamente en la mesa esperando comida.
- **Severidad**: Alta

### 2. Mesa/silla reservada para siempre cuando la mesa está sucia [CRÍTICO]
- **Archivo: Línea**: `Table.cs`, método `CancelCustomerReservation()`, líneas 826-833
- **Escenario**: Cuando un cliente se va y el estado de la mesa es `TableState.Dirty` o `TableState.Cleaning`, el método establece `currentCustomer = null` pero **retorna temprano** sin resetear `isReserved = false`, `tableState = TableState.Available`. La mesa permanece en estado `Reserved` indefinidamente, impidiendo que otros comensales se sienten.
- **Impacto**: Mesas bloqueadas permanentemente. Nuevo flujo de clientes se ve obstruido - el restaurante se llena y nunca se recupera. El jugador no puede colocar más mesas ni comensales.
- **Severidad**: Alta

### 3. Pedidos que nunca se cancelan al irse el cliente por pool [CRÍTICO]
- **Archivo: Línea**: `CustomerController.cs`, método `OnReturnToPool()`, líneas 994-1056
- **Escenario**: Cuando un cliente es devuelto al ObjectPool (cambio de escena, reinicio del juego), `OnReturnToPool()` llama a `ReleaseTableReference()` → `CancelCustomerReservation()`, pero **no invoca** `GameEvents.TriggerCustomerLeft(this)`. El `OrderBoardService.OnCustomerLeftHandler` nunca se ejecuta, por lo que las órdenes permanecen eternamente en `_activeOrders` con estado `Pending` o `Cooking`.
- **Impacto**: El OrderBoard muestra pedidos fantasma que nunca se cancelan. La UI de comandas acumula órdenes indefinitely. Propinas y oro pueden acumularse incorrectamente para pedidos ya descartados.
- **Severidad**: Alta

---

## Bugs de Severidad Media

### 4. Propinas/uoro cobradas dos veces [MEDIA]
- **Archivo: Línea**: `OrderBoardService.cs`, método `OnCustomerServedHandler()`, líneas 164-186
- **Escenario**: Cuando un cliente es servido, el handler itera sobre `_activeOrders` y crea objetos `OrderOutcome`. Si el mismo pedido/cliente es procesado múltiples veces (posibles condiciones de carrera en ladispatch de eventos o invocaciones duplicadas), los resultados se generan varias veces. El `OrderOutcome` incluye información que podría usarse para awarder gold/tips, por lo que una doble emisión duplicaría el premio.
- **Impacto**: El jugador recibe propinas y oro duplicados por un mismo servicio de comida. Economía desbalanceada.
- **Severidad**: Media

### 5. Paciencia que baja dos veces o comportamiento inconsistente [MEDIA]
- **Archivo: Línea**: `CustomerController.cs`, `Update()` líneas 367-388 y `ReactToMusicTrack()` línea 431
- **Escenario**: Dado que `currentPatience` nunca disminuye automáticamente (Bug #1), pero `ReactToMusicTrack()` sí la aumenta en `15% de maxPatience`, existe un desbalance donde la música puede "restaurar" paciencia que nunca se fue, creando un efecto de paciencia eterna para clientes que escuchan radio. Si se agregara un temporizador de decremento de paciencia después, la interacción con música crearía comportamiento impredecible.
- **Impacto**: Comportamiento de paciencia inconsistente - la radio mantiene a los clientes felices indefinidamente.
- **Severidad**: Media

### 6. Cliente sale por lugar distinto a `Entrance_DoubleDoors` [MEDIA]
- **Archivo: Línea**: `CustomerController.cs`, método `LeaveRestaurantRoutine()`, línea 2508
- **Escenario**: El cliente camina hacia `exitGridPos` (por defecto `(16, 15)`, el umbral interior de `Entrance_DoubleDoors`). Pero en juegos guardados, la posición de salida viene de los datos de guardado del comensal restaurado, que puede tener coordenadas diferentes. Si el pathfinding falla o la celda de salida está obstruida, el cliente puede intentar atravesar muros o salir por una ubicación no prevista.
- **Impacto**: Clientes atascados dentro de la geometría, o aparición visual saliendo por lugares incorrectos. Quebrabre de inmersión y posible bloqueo de la puerta para otros comensales.
- **Severidad**: Media

### 7. Cliente atascado sin mesa ni pedido [MEDIA]
- **Archivo: Línea**: `CustomerManager.cs`, método `SpawnLoop()`, línea 333
- **Escenario**: La condición `HasAvailableTables()` solo verifica si **alguna** mesa tiene una silla disponible, sin considerar el tamaño del grupo o si la mesa es compatible. Un cliente individual podría spawnarse, fallar al encontrar una mesa adecuada y quedarse atrapado en el estado `FindingTable`/`WalkingToTable` sin nunca ser sentado. Para grupos, el problema es peor: `SelectPartySize()` puede elegir un tamaño de 5-8, pero si solo hay mesas 1x1 disponibles, el grupo no encuentra acomodo.
- **Impacto**: Comensales deambulan sin mesa, nunca reciben pedido, experiencia de gameplay rota.
- **Severidad**: Media

### 8. Auto-detección de sillas falla cuando GridManager es nulo [BAJA]
- **Archivo: Línea**: `Chair.cs`, método `AutoDetectAdjacentTable()`, líneas 117-121
- **Escenario**: Si `GridManager.Instance == null` (escenas sin grid o modo edición), el método salta directamente a `EnsureDefaultFacingWhenUnlinked()` sin intentar vincularse a ninguna mesa adyacente. La silla queda desvinculada (`attachedTable = null`) y nunca detectará una mesa disponible, incluso si esta se coloca después.
- **Impacto**: En configuraciones específicas o después de cargar juegos guardados sin grid inicializado, las sillas no se asocian a mesas, impidiendo que comensales se sienten.
- **Severidad**: Baja

---

## Bugs de Severidad Baja

### 9. Partida individual convertido en cliente único cuando falla reserva de grupo [BAJA]
- **Archivo: Línea**: `CustomerManager.cs`, método `SpawnLoop()`, líneas 338-351
- **Escenario**: Si el intento de reservar un grupo falla (`!HasAvailableTableForParty(pSize)`), el código cae de regreso a `SpawnCustomer()` que crea un comensal individual. Este cliente individual busca mesa mediante `HasAvailableTables()`, que puede encontrar una mesa 1x1, pero el comensal spawned individualmente no tiene la lógica de grupo para coordinarse con otros. El resultado es un cliente suelto que podría no encontrar mesa compatible.
- **Impacto**: Clientes sueltos esporádicos que no se integran en el sistema de reservas. Flujo irregular pero no bloqueante.
- **Severidad**: Baja

### 10. Mesa marcada como `Reserved` persistente después de cancelar reserva de grupo [BAJA]
- **Archivo: Línea**: `CustomerPartyController.cs`, método `DisbandPartyAndLeave()`, líneas 290-315
- **Escenario**: Cuando un partido se disuelve, `targetTable.CancelPartyReservation(this)` se ejecuta, pero si `targetTable` ya es `null` (por ejemplo, la mesa fue destruida o cambiada de escena), la cancelación se omite silenciosamente. La mesa podría retener el estado `isReserved = true` o `tableState = TableState.Reserved` en la nueva instancia.
- **Impacto**: Mesas reservadas fantasma en transiciones de escena. Menor frecuencia, pero posible en flujos de juego que cambian de escena frecuentemente.
- **Severidad**: Baja

---

## Metodologia de Detection

Los bugs fueron identificados mediante:
1. **Revisión exhaustiva** de 6 scripts clave del flujo de clientes
2. **Búsqueda de patrones** de inicialización vs. limpieza (spawn vs. return-to-pool)
3. **Análisis de flujos** de eventos estáticos (`GameEvents.OnCustomerLeft`, `OnCustomerServed`)
4. **Verificación** de que todos los caminos de salida (leaving routine, pool return, scene transition) limpien estado apropiadamente
5. **Búsqueda de decrementadores** de paciencia y timers en los métodos `Update()`

---

## Acciones Recomendadas

1. **Corregir Bug #1**: Añadir decremento de `currentPatience -= Time.deltaTime` (o multiplicado por un factor de impaciencia) en `CustomerController.Update()`, con límite mínimo de 0. Considerar también decremento en estados `WaitingForOrderTaking` y `DecidingOrder`, no solo en `WaitingForFood`.

2. **Corregir Bug #2**: Modificar `Table.CancelCustomerReservation()` para siempre resetear el estado de la mesa a `Available` independientemente de `tableState`, o manejar el estado sucio por separado antes de liberar la mesa.

3. **Corregir Bug #3**: Añadir `GameEvents.TriggerCustomerLeft(this)` al final de `OnReturnToPool()` en `CustomerController`, o asegurar que `ReleaseAllActiveCustomersToPool()` en `CustomerManager` dispare este evento para cada cliente despawnado.

4. **Corregir Bug #4**: Revisar la lógica de claves en `OrderBoardService._activeOrders` para asegurar que cada pedido cliente-receta sea único y no se procese dos veces. Considerar usar `customerInstanceID` en lugar de o además de `CustomerSessionId`.

5. **Corregir Bug #5**: Sincronizar la lógica de música y paciencia - si la música aumenta paciencia, asegurar que el decremento natural no se compense de manera inconsistente.

6. **Corregir Bug #6**: Añadir validación de ruta en `WalkToRoutine` y/or fallback de teletransporte si el camino está obstruido. Considerar usar `NavMesh` o raycasting para verificar que el destino es alcanzable antes de iniciar el caminata.

7. **Corregir Bug #7**: Mejorar `HasAvailableTables()` y `HasAvailableTableForParty()` para filtrar mesas por capacidad compatible antes de spawnnear clientes. Considerar un sistema de "colas de espera" para clientes que no encuentran mesa inmediatamente.

8. **Corregir Bug #8**: Añadir manejo de fallback cuando `GridManager.Instance == null` en `Chair.AutoDetectAdjacentTable()`, o asegurar que GridManager siempre esté inicializado antes de que spawneen los primeros comensales.

---
*Informe generado automáticamente como parte de la auditoría R37 / R30 - Flujo de Clientes.*