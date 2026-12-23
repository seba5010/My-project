# AUDIT_COCINA — Auditoría del flujo de cocina (SOLO LECTURA)

- **Proyecto:** Villa del Chef (Unity 6, 2D) · `D:\escritorio\juego creado\My project`
- **Fecha:** 2026-12-21
- **Agente:** SubQ Savant 1.4 Free (OpenCode)
- **Alcance:** `CookingStation`, `CookStationUI`, `KitchenActor`, `RecipePreparationTime`, cadena de insumos (lavar/descongelar/preparar), consumo de inventario, `DeliveryCounter`, refrigerador/congelador y perecederos.
- **Método:** lectura estática del código con evidencia `archivo:línea`. **No se ejecutó Unity**, no se compiló, no se tocó código ni assets, no se hicieron operaciones de git. El único archivo escrito es este informe.
- **Convención de confianza:**
  - **CONFIRMADO:** se deduce directamente del código actual.
  - **SOSPECHA:** depende de orden de ejecución o de estado de escena que no se pudo verificar sin Play Mode.
- **Severidad:** ALTA (pierde progreso, bloquea el flujo o duplica platos), MEDIA (degrada de forma relevante o bloquea actores temporalmente), BAJA (UX/deuda menor).

---

## Resumen ejecutivo

| ID | Severidad | Título | Sistemas |
|----|-----------|--------|----------|
| H-01 | **ALTA** | Los sockets de las estaciones de cocina se persisten dos veces (sistema genérico + `CookingStation`) | `FurnitureSocketHost`, `CookingStation`, `SaveManager` |
| H-02 | **ALTA** | Los platos caducados del mostrador no tienen salida y bloquean la capacidad para siempre | `DeliveryCounter`, `DishInstance`, `PreservationManager` |
| H-03 | **ALTA** | Servir directamente a un comensal no limpia `KitchenActor.CarriedDish`: bloquea al actor y permite duplicar el plato | `CustomerController`, `KitchenActor`, `DeliveryCounter` |
| H-04 | **MEDIA-ALTA** | El tiempo offline de la sesión se vuelve a aplicar en cada recarga de `02_Restaurant` | `SaveManager`, `CookingStation` |
| H-05 | **MEDIA** | Electrodomésticos y crafting terminan durante la pausa por reloj de pared | `ApplianceWorkstation`, `CraftingStation`, `CraftingManager` |
| H-06 | **MEDIA** | Plato en mano sin salida cuando el mostrador está lleno; el ayudante queda bloqueado en bucle | `DeliveryCounter`, `KitchenActor`, `WorkerController` |
| H-07 | **MEDIA** | Un plato de desborde invalida una reserva de mostrador ya concedida | `DeliveryCounter`, `WorkerController` |
| H-08 | **MEDIA** | Los temporizadores de perecederos persisten por `itemID` tras consumir el stock | `PreservationManager`, `InventoryManager` |
| H-09 | **MEDIA** | El almacenamiento en frío no caduca; `storedTimestampSeconds` es un campo muerto y retirar “rejuvenece” | `PreservationManager`, `SaveData` |
| H-10 | **MEDIA** | `TakeSpecificDish` ignora `isReserved`: las UIs de frío pueden sustraer/destruir platos reservados o ya tomados | `DeliveryCounter`, `PreservationManager`, `PreservationUI`, `MicrowaveUI` |
| H-11 | **MEDIA** | Al recoger un plato del mostrador, el realineado de sockets puede dejarlo inactivo/invisible | `DeliveryCounter`, `FurnitureSocketHost` |
| H-12 | **MEDIA** | Recalentar un plato guardado sin `DeliveryCounter` elimina la entrada y deja el plato huérfano en (0,0,0) | `PreservationManager`, `MicrowaveUI` |
| H-13 | **MEDIA / OBSERVACIÓN** | El teléfono abierto no pausa: cocción, quemado, paciencia y timeout de preparación siguen | `PhoneUIController`, `CookingStation`, `CustomerController` |
| H-14 | **BAJA** | La edad térmica de un plato listo en estación se reinicia al cargar | `CookingStation`, `DishInstance` |
| H-15 | **BAJA** | `RecipePreparationTime` no retrocede por variantes lavadas/congeladas y estima mal la paciencia | `RecipePreparationTime`, `CustomerController` |
| H-16 | **BAJA** | Cerrar el panel de preparación impide reabrirlo; solo quedan las burbujas del mundo o el timeout de 90 s | `CookStationUI`, `CookingStation`, `KitchenStationView` |
| H-17 | **BAJA** | `Check` de recalentar no valida `CanReheatPreparedDish`: la UI ofrece un viaje que fallará al commit | `ApplianceWorkstation`, `MicrowaveUI` |
| H-18 | **BAJA** | El halo dorado de la receta seleccionada se desalinea cuando hay recetas bloqueadas | `CookStationUI` |
| H-19 | **BAJA** | El modal de `PreservationUI` es código muerto y `ing_papa` no existe | `PreservationUI`, `Resources/Ingredients` |
| H-20 | **BAJA** | `DefaultActor` usa el actor seleccionado aunque esté ocupado, aunque el chef esté libre | `KitchenActor`, `CookStationUI` |
| H-21 | **SOSPECHA** | Carrera de arranque entre `PreservationManager.Start` e `InventoryManager.Start`: se salta el spoilage offline | `PreservationManager`, `InventoryManager` |
| H-22 | **SOSPECHA** | `CraftingStation` sin `CraftingManager` queda en `Crafting` para siempre y bloquea mover/vender | `CraftingStation`, `CraftingManager` |

---

# Hallazgos detallados

## H-01 · ALTA · Doble persistencia de ocupantes de sockets de estaciones de cocina

**Ubicación**
- `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:1074-1078` (`IsManagedByDedicatedPersistence` solo excluye `Table` y `DeliveryCounter`)
- `FurnitureSocketHost.cs:1080-1137` (guarda cualquier ocupante; `DishInstance` en 1100-1114)
- `FurnitureSocketHost.cs:1259-1292` (guarda todos los hosts no gestionados) y `:1295-1320` (los restaura)
- `FurnitureSocketHost.cs:1139-1155` (`ClearAllPlacedOccupants` destruye ocupantes) y `:1157-1180`
- `Assets/_Projet/Scripts/Save/SaveManager.cs:1031` (estaciones) y `:1039` (slots de superficie)
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:156-175` (ocupa sockets para la cocción), `:374-401` (restaura el plato listo), `:476-494` (restaura el estado)
- `Assets/_Projet/Scripts/Building/BuildManager.cs:147-159` (la restauración corre un frame después de los `Start`), `:1382-1390` (ruta legacy), `:1497-1498` (restauración de slots)

**Escenario**
Cocinas un plato en la cocina y se guarda. El mismo ocupante del socket `hornilla_*` se serializa dos veces:
1. `activeCookingStations` (por `CookingStation`).
2. `surfaceSlotHosts` (por `FurnitureSocketHost`).

Al cargar:
- **Ruta con snapshot de mobiliario:** `BuildManager` destruye y recrea la estación; `RestoreAllSurfaceSlotsFromSave` (`BuildManager.cs:1498`) repuebla los sockets antes de que corra el `Start` de la nueva `CookingStation`. Luego la estación restaura su propia copia → dos platos, uno sin dueño ocupando la hornilla para siempre; se acumula un prop vacío por cada guardado/carga.
- **Ruta legacy sin snapshot:** el `Start` de la estación ya restauró el plato; un frame después `BuildManager.cs:1388` llama a `RestoreAllSurfaceSlotsFromSave`, cuyo `ClearAllPlacedOccupants` destruye ese plato. La estación queda en `DishReady` con `finishedDish == null`; si la receta no es `canSpoilOnStation`, no hay forma de recuperarla (`TakeFinishedDish` retorna null en `CookingStation.cs:326-332`).

**Impacto:** pérdida o duplicación de platos y estación bloqueada. **Confianza:** CONFIRMADO que hay doble persistencia; el resultado final exacto depende del orden (en la ruta legacy la destrucción es determinista por el retraso de un frame).

**Corrección sugerida:** incluir `CookingStation` (y todo `IProductionFeedback` con persistencia dedicada) en `IsManagedByDedicatedPersistence`; no serializar visuales de runtime como props; prueba de regresión que guarde/cargue con un plato listo en la cocina.

---

## H-02 · ALTA · Platos caducados en el mostrador sin salida posible

**Ubicación**
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:295-306` (`IsSafeToServe`: ventana de 15 min por reloj de pared)
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:301-314` (`FindMatchingDish` filtra por seguro) y `:327-343` (`TakeNextDish` también)
- `DeliveryCounter.cs:40-58` y `:65-84` (intentan conservar; `StorePreparedDish` los rechaza)
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs:508-511` (`StorePreparedDish` exige `CanBeStored`)
- `DeliveryCounter.cs:257` (`HasSpace` cuenta entradas caducadas)
- `Assets/_Projet/Scripts/Building/BuildManager.cs:548, 802, 855` (no se puede vender/mover el mostrador con platos)
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:319-327` y `Assets/_Projet/Scripts/Customers/CustomerController.cs:2065-2094, 2155-2167` (usan platos del mostrador sin comprobar seguridad para generar pedidos)

**Escenario**
Cocinas 4 platos y sales a Vicuña más de 15 minutos (o pausas, usas el teléfono o dejas el juego abierto). Al volver, los 4 tienen edad > `FreshServingWindowSeconds`:
- `FindMatchingDish`/`TakeNextDish` no los ofrecen.
- `StorePreparedDish` los rechaza.
- `PreservationUI`/`MicrowaveUI` muestran tarjetas cuyo botón falla.
- No se pueden vender con el mostrador.
- Ninguna ruta de código los elimina: `readyDishes.Remove` solo ocurre en `TakeSpecificDish` (`:322`) y `TakeNextDish` (`:337`).

El mostrador queda lleno para siempre: `RequestCollect` no puede reservar plaza, los platos se acumulan en estaciones y se queman, y los ayudantes entran en H-06. Además, `IsRecipeOrderable` y `SelectDishFromMenu` consideran esos platos como “listos”, generando pedidos que el mostrador no puede satisfacer.

**Impacto:** soft-lock del despacho de cocina. **Confianza:** CONFIRMADO.

**Corrección sugerida:** podar/limpiar platos no seguros del mostrador (con ruta a basura/compost), permitir guardarlos en frío o convertirlos en residuo, y filtrar `IsSafeToServe` al generar pedidos. Añadir prueba con plato viejo en mostrador.

---

## H-03 · ALTA · Servir directamente a un comensal no limpia el plato en mano

**Ubicación**
- `Assets/_Projet/Scripts/Customers/CustomerController.cs:247-270` (toma `actor.CarriedDish`, `ReceiveDish` y retorna sin limpiar)
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:26` (`CarriedDish { get; private set; }`, sin método para limpiarlo)
- `KitchenActor.cs:122-123` (`Available` exige `CarriedDish == null`)
- `KitchenActor.cs:490-507` (`RequestDeposit` vuelve a usar `CarriedDish`)
- `KitchenActor.cs:689-708` (lo persiste en `kitchenCarriedDishes`)
- `Assets/_Projet/Scripts/Restaurant/Table.cs:1384-1407` (al terminar de comer se destruye el plato)
- `DeliveryCounter.cs:209-218` (el plato llevado se fusiona al mostrador al cargar)

**Escenario**
Un actor lleva un plato que coincide con el pedido y el jugador toca al comensal. `ReceiveDish` acepta y coloca el plato en la mesa, pero `actor.CarriedDish` sigue apuntando a él. Consecuencias:
1. El actor queda bloqueado: no puede cocinar ni recoger nada más (`Available == false`).
2. Si el jugador toca el mostrador, `RequestDeposit` vuelve a depositar el plato ya servido: un camarero puede servirlo otra vez, y cuando el primer comensal termina, `MarkSlotEaten` destruye el plato compartido → entrada fantasma en `readyDishes` y posible pérdida de la comida del segundo comensal.
3. Si se guarda en ese estado, el plato se guarda dos veces: en la mesa y en `kitchenCarriedDishes` (`KitchenActor.cs:689-708` + `DeliveryCounter.cs:209-218`).

**Impacto:** duplicación, doble servicio y bloqueo de actor. **Confianza:** CONFIRMADO (el setter es privado y no existe otro método que lo limpie).

**Corrección sugerida:** añadir `KitchenActor.ConsumeCarriedDish(DishInstance dish)` y llamarlo cuando `ReceiveDish` devuelve true; rechazar en `RequestDeposit` platos ya servidos (`targetCustomer != null` o padre bajo una mesa); prueba de regresión.

---

## H-04 · MEDIA-ALTA · El tiempo offline se reaplica en cada recarga de `02_Restaurant`

**Ubicación**
- `Assets/_Projet/Scripts/Save/SaveManager.cs:81` (`OfflineSecondsElapsed`), `:405-409` (cálculo), `:444` y `:473` (asignación al cargar), `:1235` (único reset, al crear partida nueva)
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:485-494` (lo usa en cada `Start`/restauración)
- `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:128-133` (guarda antes de salir)
- `Assets/_Projet/Scripts/NPC/RestaurantDoorTrigger.cs:52-62` (entra)
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:368-417` (`LoadScene` de ida y vuelta)

**Escenario**
Abres el juego tras 2 h ausente: `OfflineSecondsElapsed = 7200` y se aplica una vez a las estaciones (correcto). Luego sales a Vicuña y vuelves: la escena `02_Restaurant` se recarga, cada `CookingStation.Start` lee otra vez los mismos 7200 s y los suma a los temporizadores guardados. Una receta recién puesta termina —o se quema— al instante. Se repite en cada entrada/salida dentro de la misma sesión.

**Impacto:** estaciones saltan de estado y se queman platos sin que el jugador haya estado ausente. **Confianza:** CONFIRMADO (SaveManager es `DontDestroyOnLoad` y el valor no se consume).

**Corrección sugerida:** consumir el offline una sola vez (reset tras aplicar o persistir un timestamp de última aplicación); o calcular por estación desde los timestamps ya guardados. Prueba: recargar la escena dos veces con el mismo `SaveManager` y verificar que no avanza de más.

---

## H-05 · MEDIA · Electrodomésticos y crafting terminan durante la pausa

**Ubicación**
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:75-80` (rama `DateTimeOffset.UtcNow >= finishUtc` dentro de `Update`) y `:247` (fija `finishUtc`)
- `Assets/_Projet/Scripts/Crafting/CraftingStation.cs:79-102` (reloj de pared en `TickCrafting`), `:177-179`, `:188-191`
- `Assets/_Projet/Scripts/Managers/CraftingManager.cs:57-72` (tick cada 0.5 s de tiempo escalado)
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:660-679` (`Time.timeScale = 0`)
- Contraste: `CookingStation.cs:189-222` usa solo `Time.deltaTime`

**Escenario**
Pones un descongelado/lavado/horneado en un electrodoméstico y pausas. `Update` se sigue llamando con `timeScale = 0`; como la comprobación del reloj de pared no depende de `deltaTime`, el trabajo pasa a `DishReady` mientras el juego está en pausa. En `CraftingStation` la corrutina se detiene durante la pausa, pero al reanudar `now` ya superó `craftFinishTimestampUTC` y el trabajo termina de golpe; si es perecedero, el excedente puede quemarlo en el siguiente tick. `CookingStation` sí se congela.

**Impacto:** comportamiento inconsistente de la pausa y posible quema de platos. **Confianza:** CONFIRMADO para `ApplianceWorkstation`; CONFIRMADO por lógica para el catch-up de crafting al reanudar.

**Corrección sugerida:** gatear por `Time.timeScale > 0` o usar tiempo escalado; dejar el avance offline explícito en `OnApplicationPause`. Prueba con reloj falso.

---

## H-06 · MEDIA · Plato en mano sin salida cuando el mostrador está lleno

**Ubicación**
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:19-38` (si falla `RequestDeposit`, retorna sin ofrecer frío)
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:490-496` (`RequestDeposit` exige `TryReserveKitchenSlot`)
- `KitchenActor.cs:562-577` (`FinishTask` deja `worker.SetKitchenControl(CarriedDish != null)`)
- `Assets/_Projet/Scripts/Workers/WorkerController.cs:76-78`, `:390-406` (la IA no trabaja si `kitchenControlled`) y `:1179-1214` (`ReturnDishRoutine` reintenta cada segundo sin intentar conservar)
- `ApplianceWorkstation.cs:125-129` (la opción “guardar plato” solo existe para platos ya en el mostrador)

**Escenario**
El mostrador está a capacidad y un actor lleva un plato (por un depósito fallido, una tarea cancelada o una recuperación de reserva huérfana). Tocar el mostrador no deposita y no abre el frío; la cocina no ofrece guardar un plato en mano. El ayudante queda con `kitchenControlled = true` y su `ReturnDishRoutine` entra en bucle mientras `AddDish` falle. Con el mostrador lleno de platos caducados (H-02), es permanente hasta recargar escena.

**Impacto:** actor bloqueado; se recupera al recargar escena, no en la partida. **Confianza:** CONFIRMADO.

**Corrección sugerida:** si el depósito falla, ofrecer `StorePreparedDish` o abrir la UI del frío; en `ReturnDishRoutine`, intentar `TryPreserveCarriedDish` antes de esperar; permitir guardar un plato en mano desde el electrodoméstico.

---

## H-07 · MEDIA · El desborde del mostrador invalida una reserva ya concedida

**Ubicación**
- `DeliveryCounter.cs:257` (`HasSpace`), `:267-274` (`DepositKitchenDish` quita el slot y luego `AddDish`), `:295-299` (`ForceAddOverflowDish`)
- `WorkerController.cs:228-237` (devuelve plato con desborde)
- `KitchenActor.cs:94-104` (idem al desactivarse)

**Escenario**
Capacidad 4: hay 3 platos listos y un actor reserva el cuarto slot. Un ayudante desactivado o un actor deshabilitado devuelve su plato con `ForceAddOverflowDish` → 5 platos. El actor reservado llega a depositar: se elimina su slot y `AddDish` falla porque `readyDishes.Count == 4`. El slot se pierde y el actor conserva el plato; el ayudante queda bloqueado (H-06).

**Impacto:** plato en mano y reserva perdida. **Confianza:** CONFIRMADO.

**Corrección sugerida:** si `AddDish` falla en `DepositKitchenDish`, reinsertar la reserva y retornar false, o depositar en desborde; hacer que `ForceAddOverflowDish` respete las reservas activas.

---

## H-08 · MEDIA · Los temporizadores de perecederos sobreviven al consumo del stock

**Ubicación**
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs:148-210` (el timer es por `itemID`, solo avanza si el ítem existe en inventario), `:180-185`, `:680-712` (se guarda completo), `:100-106` (se restaura)
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:179-198` (`ConsumeIngredients` no notifica a PreservationManager)

**Escenario**
Una pila de tomates llega a 700/720 s de deterioro y toda se consume en recetas. El timer queda congelado en 700 en el diccionario y se guarda. Días después compras 1 tomate: en el siguiente tick de 5 s retoma desde 700 y se descompone casi al instante. No hay poda de IDs sin stock.

**Impacto:** ingredientes recién comprados/hervidos caducan de inmediato. **Confianza:** CONFIRMADO.

**Corrección sugerida:** podar timers de IDs con stock 0 tras consumir, o guardar el estado de perecedero por stack/instancia y resetearlo al adquirir.

---

## H-09 · MEDIA · El almacenamiento en frío no caduca y el retiro “rejuvenece”

**Ubicación**
- `PreservationManager.cs:320-354` (`StoreInColdStorage` escribe `storedTimestampSeconds` en `:342`)
- `PreservationManager.cs:356-379` (`RetrieveFromColdStorage` busca solo por `itemID` en `:360`, ignora `isFrozen`, y pone el timer a 0 en `:372`)
- `Assets/_Projet/Scripts/Save/SaveData.cs:202-209` (`ColdStorageItemEntry.storedTimestampSeconds`)

**Escenario**
Guardas carne en el refrigerador durante una semana. `storedTimestampSeconds` se escribe pero **ningún código lo lee** (a diferencia de los platos guardados, que sí se evalúan con `expiresAtTimestampSeconds`). No hay caducidad para insumos en frío. Al retirarlos, el timer de perecedero se resetea a 0, por lo que vuelven como nuevos. Además, `RetrieveFromColdStorage` puede retirar la entrada congelada cuando se pedía la refrigerada, porque no compara `isFrozen`.

**Impacto:** la conservación no tiene límite y el retiro lava la edad. **Confianza:** CONFIRMADO.

**Corrección sugerida:** evaluar caducidad de `ColdStorageItemEntry` usando `storedTimestampSeconds` y `isFrozen`; eliminar/convertir los caducados; comparar `isFrozen` al retirar.

---

## H-10 · MEDIA · Las UIs de frío pueden sustraer o destruir platos reservados

**Ubicación**
- `DeliveryCounter.cs:316-325` (`TakeSpecificDish` limpia `isReserved` sin consultar al dueño)
- `Assets/_Projet/Scripts/UI/PreservationUI.cs:171-201` y `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:301-345` (tarjetas sin filtrar `isReserved`)
- `PreservationManager.cs:508-517` (ignora el retorno de `TakeSpecificDish` y destruye el plato igualmente)
- Reservas: `KitchenActor.cs:226-229`, `WorkerController.cs:463-470`

**Escenario**
Un ayudante reserva un plato del mostrador para una mesa. El jugador abre la UI del microondas/refrigerador y pulsa “Refrigerar” sobre la misma tarjeta: `TakeSpecificDish` le quita la reserva y lo elimina; `StorePreparedDish` lo guarda y destruye. El ayudante llega y no encuentra el plato. Variante: la tarjeta quedó obsoleta porque un camarero ya tomó el plato; al pulsar, `TakeSpecificDish` retorna null pero `StorePreparedDish` igual destruye el plato que el camarero lleva en la mano.

**Impacto:** entrega cancelada y destrucción de un plato en tránsito. **Confianza:** CONFIRMADO (las tarjetas no filtran reservas y el retorno se ignora).

**Corrección sugerida:** filtrar `!dish.isReserved` en las UIs; que `TakeSpecificDish` rechace platos reservados salvo para su dueño (`TakeReservedDish(actor, dish)`); no destruir si el plato no estaba donde se esperaba.

---

## H-11 · MEDIA · El realineado de sockets puede ocultar el plato recién recogido

**Ubicación**
- `DeliveryCounter.cs:316-325` (`TakeSpecificDish` llama a `RealignDishes` antes de devolver)
- `DeliveryCounter.cs:560-631` (libera sockets en `:564-568` y reocupa en `:584-594`)
- `FurnitureSocketHost.cs:876-907` (`Occupy` desactiva los demás hijos del socket en `:891-904`), `:912-922` (`Release`), `:1023-1034` (`RestoreHiddenDecorations`)

**Escenario**
Mostrador con 2+ platos en sockets de bandeja. Un camarero/chef toma uno: `TakeSpecificDish` ya lo quitó de `readyDishes` pero **todavía es hijo de su socket** cuando corre `RealignDishes`. El realineado reasigna sockets a los platos restantes; si uno cae en el socket del plato tomado, `Occupy` desactiva ese plato y lo registra en `HiddenDecorations`. Luego el llamador lo reparenta al actor, pero sigue inactivo/invisible. En el siguiente `Release` del socket se reactiva bajo el actor o el mostrador, fuera de contexto.

**Impacto:** plato invisible en mano de forma intermitente; reactivación tardía en el padre equivocado. **Confianza:** CONFIRMADO por lógica; intermitente según orden de sockets.

**Corrección sugerida:** reparentar el plato antes de realinear, o excluir el plato retirado de `HiddenDecorations` y reactivarlo al reparentar.

---

## H-12 · MEDIA · Recalentar un plato guardado sin mostrador lo pierde

**Ubicación**
- `PreservationManager.cs:547-609`: comprobación de espacio solo si `DeliveryCounter.Instance != null` (`:563`), eliminación de la entrada (`:575`), spawn en `Vector3.zero` si no hay mostrador (`:579-580`), `AddDish` solo si hay mostrador (`:600-603`)
- `MicrowaveUI.cs:176-187` (llama a `ReheatStoredDish` cuando no hay estación activa)

**Escenario**
Escena o sala con frío/microondas pero sin `DeliveryCounter` (o con el mostrador desactivado): el jugador pulsa recalentar. No se comprueba espacio, se borra la entrada guardada, se crea el plato en (0,0,0) y no se agrega a ningún contenedor. El plato queda huérfano y la entrada desaparece.

**Impacto:** pérdida del plato guardado. **Confianza:** CONFIRMADO (el requisito de “sin mostrador” es el que no se da hoy en `02_Restaurant`, por eso es latente).

**Corrección sugerida:** exigir mostrador o un actor/spawn que reciba el plato; si no, conservar la entrada y devolver null.

---

## H-13 · MEDIA / OBSERVACIÓN · El teléfono abierto no pausa la simulación

**Ubicación**
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1143-1149` (`IsOpenForTests`/`BlocksWorldInput`; no toca `Time.timeScale`)
- `CookingStation.cs:189-222` (sigue con `Time.deltaTime`)
- `CustomerController.cs:1476-1514` (paciencia con `Time.deltaTime`)
- `PreservationManager.cs:63-74` (deterioro ambiental)
- `KitchenActor.cs:148-152` (timeout de preparación de 90 s)

**Escenario**
Abres el teléfono mientras algo se cocina. El teléfono solo bloquea entrada y cámara (`TouchInputManager`, `PlayerController`, `CameraController2D`); `timeScale` sigue en 1. La cocción, el quemado de estación, la paciencia de los comensales, el deterioro de perecederos y el timeout de preparación continúan detrás del overlay. Un plato puede quemarse o un cliente irse mientras revisas misiones.

**Impacto:** pérdida de platos/clientes si se espera que el teléfono pause; si la intención es que el mundo siga, es una observación de diseño. **Confianza:** CONFIRMADO el comportamiento; la intención no está documentada en el código.

**Corrección sugerida:** si debe pausar, usar `timeScale = 0` (o una pausa de simulación dedicada) mientras `BlocksWorldInput`; si no, documentarlo y/o pausar solo los temporizadores críticos.

---

## H-14 · BAJA · La edad térmica del plato listo en estación se reinicia al cargar

**Ubicación**
- `CookingStation.cs:374-401` (`RestoreReadyDish` → `DishInstance.Setup`)
- `CookingStation.cs:476-494` (restaura `readyElapsed` de la estación, no la edad del plato)
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:91-97` (`Setup` llama `MarkFresh`), `:313-322` (`MarkFresh` reinicia timestamp y `reheatCount`)
- Contraste: `DeliveryCounter.cs:236` usa `RestoreThermalState`

**Escenario**
Un plato listo lleva 10 minutos en una estación que no se quema (`canSpoilOnStation = false`). Guardas y cargas: el plato se recrea como “fresco”. Al recogerlo y llevarlo al mostrador tiene 15 minutos nuevos de ventana, aunque ya era viejo.

**Impacto:** rejuvenecimiento de perecederos en estaciones. **Confianza:** CONFIRMADO.

**Corrección sugerida:** persistir `stateChangedTimestampSeconds`, `preservationState` y `reheatCount` del plato de estación y restaurarlos sin incrementar contadores.

---

## H-15 · BAJA · `RecipePreparationTime` estima mal la cadena lavado/descongelado

**Ubicación**
- `Assets/_Projet/Scripts/Cooking/RecipePreparationTime.cs:86-122` (descongelado solo si el ingrediente requerido está `Congelado` en `:97`; lavado solo si el requerido tiene `washedVariant` en `:98-102`)
- `CustomerController.cs:1404-1409` (la paciencia depende de esa estimación)

**Escenario**
Una receta requiere `ing_tomate_lavado`: su `washedVariant` es null (`ing_tomate_lavado.asset:26`), así que no suma los 3 s de lavado aunque el jugador solo tenga tomate crudo. Si solo tiene `ing_tomate_congelado`, tampoco suma los 8 s de descongelado porque el ingrediente requerido no está congelado. Al revés, una receta que requiere tomate crudo suma lavado aunque no lo necesite. La paciencia queda subestimada o sobreestimada.

**Impacto:** comensales con paciencia insuficiente para la cadena real (o demasiado generosa). **Confianza:** CONFIRMADO.

**Corrección sugerida:** resolver la cadena hacia atrás (`previousStage`, `thawedVariant`, índice inverso de `washedVariant`) o considerar el inventario real; prueba con variantes lavadas/congeladas requeridas.

---

## H-16 · BAJA · Cerrar el panel de preparación impide reabrirlo

**Ubicación**
- `Assets/_Projet/Scripts/UI/CookStationUI.cs:253-255` (`OpenForStation` exige `Idle`) y `:292` (`Close` limpia target)
- `CookingStation.cs:149-152` (timeout de 90 s) y `:278-293` (estado `Preparing`)
- `KitchenStationView.cs:148-166` (burbujas de pasos en el mundo)

**Escenario**
Inicias la preparación con el chef y cierras el panel (sombra, ✕ o ESC). La estación está en `Preparing`, así que el panel no se puede reabrir; los pasos solo se pueden tocar en las burbujas del mundo. Si quedan tras el teléfono, fuera de pantalla o en modo construcción, el actor espera 90 s y aborta, reseteando la estación.

**Impacto:** experiencia confusa; preparación perdida por timeout. **Confianza:** CONFIRMADO.

**Corrección sugerida:** permitir reabrir el panel en `Preparing` como vista de progreso, o mantenerlo abierto hasta que termine la tarea.

---

## H-17 · BAJA · Recalentar ofrece operaciones que fallarán en el commit

**Ubicación**
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:206-218` (`Check` de `ReheatDish` solo exige `HasStoredDish`, en `:215`)
- `PreservationManager.cs:456-462` (`CanReheatPreparedDish` exige `Chilled` y `reheatCount < Max`)
- `MicrowaveUI.cs:161-189` (muestra “Calentar” para congelados/caducados)

**Escenario**
Un plato guardado está congelado, descongelándose o ya recalentado. La UI muestra “♨️ Calentar al Vapor”. `Check` pasa, el actor camina al microondas y `Commit` llama a `TryTakeStoredDishForProduction`, que rechaza por `CanReheatPreparedDish`. Viaje perdido y mensaje de fallo.

**Impacto:** tiempo del actor desperdiciado y confusión. **Confianza:** CONFIRMADO.

**Corrección sugerida:** usar `CanReheatPreparedDish` en `Check` y en la UI; mostrar “Descongelar” para congelados.

---

## H-18 · BAJA · Halo de receta seleccionada desalineado

**Ubicación**
- `Assets/_Projet/Scripts/UI/CookStationUI.cs:409-486` (los halos se crean primero para desbloqueadas y luego bloqueadas)
- `CookStationUI.cs:491` (`recipeHalos[i].SetActive(i == selectedIndex)`, donde `selectedIndex` indexa la lista original `recipes`)

**Escenario**
Con recetas bloqueadas y desbloqueadas mezcladas en el orden del menú, el halo dorado se activa en la ficha equivocada. La receta que realmente se cocina es la correcta; el resaltado miente.

**Impacto:** confusión visual. **Confianza:** CONFIRMADO.

**Corrección sugerida:** guardar halos por `recipeID` o por índice de la lista renderizada y resolver la selección contra esa misma lista.

---

## H-19 · BAJA · `PreservationUI` es código muerto y contiene IDs inexistentes

**Ubicación**
- `Assets/_Projet/Scripts/UI/PreservationUI.cs:45-55` (el panel se crea y se desactiva), `:73-86` (`OpenTab` delega a electrodomésticos, nunca activa `panelRoot`), `:88-90` (`RefreshCurrentTab` retorna si el panel está inactivo), `:125-160` (lista fija de lavado), `:444-558` (jerarquía del modal)
- `Resources/Ingredients` no contiene `ing_papa`; la papa cruda canónica es `ing_potato` (`ing_potato.asset:15`)

**Escenario**
`OpenTab` abre la UI del electrodoméstico correspondiente, pero el modal propio de `PreservationUI` nunca se muestra. Sus pestañas, tarjetas y listas fijas son inalcanzables. Además, la tarjeta de papa para lavar nunca aparecería aunque se reviviera, porque `Resources.Load("Ingredients/ing_papa")` es null.

**Impacto:** deuda de mantenimiento; funcionalidad duplicada en las UIs de electrodomésticos. **Confianza:** CONFIRMADO.

**Corrección sugerida:** eliminar el modal muerto o conectarlo; usar `ing_potato` o listas derivadas de `Resources`.

---

## H-20 · BAJA · `DefaultActor` ignora si el actor seleccionado está ocupado

**Ubicación**
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:24-25` (`DefaultActor` solo comprueba `isActiveAndEnabled`)
- `KitchenActor.cs:122-130` (`Available` es más estricto)
- `CookStationUI.cs:311` (muestra el actor seleccionado)

**Escenario**
El jugador selecciona al ayudante y este está ocupado o lleva un plato. `DefaultActor` lo devuelve porque sigue activo; al iniciar una cocción `Begin` falla con “Personaje ocupado” aunque el chef esté libre. El jugador debe reseleccionar.

**Impacto:** fricción y acciones que parecen no funcionar. **Confianza:** CONFIRMADO.

**Corrección sugerida:** que `DefaultActor` prefiera un actor disponible, o que la UI muestre disponibilidad y haga fallback al chef.

---

## H-21 · SOSPECHA · Carrera de arranque entre `PreservationManager` e `InventoryManager`

**Ubicación**
- `PreservationManager.cs:57-61` (`Start` llama `ApplyOfflineSpoilage`) y `:110-146` (usa `InventoryManager.GetAllItems()`)
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:37-65` (`Start` carga el inventario y hace `inventory.Clear()` en `:44`)
- No hay `MonoManager.asset` de orden de ejecución en `ProjectSettings/`

**Escenario**
Si en una escena ambos `Start` coinciden y `PreservationManager.Start` corre antes, el spoilage offline ve el inventario vacío (no hace nada) y cualquier ítem descompuesto que agregue sería borrado por el `Clear` de `InventoryManager.Start`. Si corre después, funciona. El orden de `Start` no está garantizado.

**Impacto:** el spoilage offline se salta silenciosamente. **Confianza:** SOSPECHA (depende del orden real).

**Corrección sugerida:** cargar el inventario en `Awake` o mover el spoilage offline a un frame posterior / a `OnLoadGame`.

---

## H-22 · SOSPECHA · `CraftingStation` sin `CraftingManager` queda ocupada para siempre

**Ubicación**
- `Assets/_Projet/Scripts/Crafting/CraftingStation.cs:58-66` (solo se registra si el manager existe) y `:79-102` (`TickCrafting` solo lo llama el manager)
- `Assets/_Projet/Scripts/Managers/CraftingManager.cs:51-72` (arranca la corrutina de tick)
- `ApplianceWorkstation.cs:59` (`BlocksBuilding` mientras no esté Idle)

**Escenario**
Si `CraftingManager` no existe (escena abierta sin bootstrap, manager destruido o desactivado), una elaboración iniciada nunca recibe ticks: queda en `Crafting`, bloquea mover/vender el mueble y no hay forma de recuperarla desde el juego.

**Impacto:** estación bloqueada. **Confianza:** SOSPECHA (normalmente `RestaurantBootstrap` crea el manager).

**Corrección sugerida:** tick de respaldo en `CraftingStation.Update` o un watchdog que libere/queme la elaboración si el manager falta.

---

# Verificado sin hallazgo

Estos puntos se trazaron y **no** muestran el bug que se buscaba:

1. **Doble consumo de ingredientes en `CookingStation`:** `CommitCooking` revalida receta, utensilios, estación, desbloqueo e inventario antes de consumir una sola vez (`CookingStation.cs:294-310`). Tras el commit el estado pasa a `Cooking` y `TaskOwner` se limpia, por lo que un segundo commit falla. Cubierto por `CookingTransactionEditModeTests` T1/T2.
2. **Cocción sin ingredientes:** `CanCook` (`CookingStation.cs:259-269`), `RequestCook` (`KitchenActor.cs:132-138`), `ReservePreparation` (`:278-283`) y `CommitCooking` (`:294-310`) comprueban stock. En electrodomésticos, `Check`/`Reserve`/`Commit` (`ApplianceWorkstation.cs:206-249`) y `CraftingStation.StartCraftingImmediate` (`CraftingStation.cs:110-186`) también validan y consumen una sola vez.
3. **CraftingStation resetea antes de entregar:** `CollectCraftedItemImmediate` y `TakeCraftedDishImmediate` (`CraftingStation.cs:205-258`) limpian el estado antes de añadir la salida, evitando doble recolección.
4. **Serialización de tareas de `KitchenActor`:** `Begin`/`Available` impiden dos tareas simultáneas en el mismo actor, y `FinishTask` libera estación, electrodoméstico, mostrador y reservas desde el `finally` (`KitchenActor.cs:122-138, 562-577`).
5. **Pausa de `CookingStation` y clientes:** `CookingStation.Update` y la paciencia usan `Time.deltaTime`; con `PauseMenuUI` en `timeScale = 0` se detienen (el teléfono es otra historia, H-13).
6. **Capacidad y reservas del mostrador:** `HasSpace`/`TryReserveKitchenSlot`/`DepositKitchenDish` son coherentes entre sí salvo el desborde (H-07) y los platos caducados (H-02).
7. **Cerrar `CookStationUI` no cancela la tarea en curso:** `Close` solo oculta la vista (`CookStationUI.cs:292`); el actor sigue. El problema es que no se puede reabrir (H-16), no que se pierda el plato en ese cierre.

---

# Preguntas puntuales del encargo → resultado

| Pregunta | Resultado |
|---|---|
| ¿Ingredientes consumidos dos veces o no consumidos? | Sin hallazgo en el camino principal de cocción/elaboración. Sí hay duplicación/destrucción de **platos** en H-03 y H-10. |
| ¿Se puede iniciar cocción sin ingredientes? | No en las rutas auditadas; ver “Verificado sin hallazgo” 1-3. |
| ¿Se pierde un plato si se cierra la UI a mitad? | No por el cierre de `CookStationUI`; sí puede quedar una preparación inacabada y no reabrible (H-16). Pérdidas reales por otras rutas: H-01 y H-12. |
| ¿Estación ocupada para siempre? | H-01 (plato destruido, estación en `DishReady`), H-22 (crafting sin manager) y H-02 (mostrador lleno de caducados). |
| ¿Temporizador sigue con pausa o teléfono abierto? | Pausa: H-05 (electrodomésticos/crafting) y H-04 (offline reaplicado). Teléfono: H-13. |
| ¿Plato que nunca llega al mostrador lleno? | H-02, H-06 y H-07. |

---

# Limitaciones

- Todo el análisis es estático: no se ejecutó Unity, no se abrió la escena en Play Mode ni se corrieron tests. Las repro-pasos no se verificaron en runtime.
- No se inspeccionaron prefabs, `.asset` ni la `.unity` para validar el orden real de `Start` en cada objeto; los hallazgos que dependen de ello se marcan SOSPECHA.
- No se auditó `05_Vicuna` salvo lo necesario para razonar las transiciones de escena.
- Se leyó el código actual del repositorio; los informes previos (`QA_COCINA_ESTACIONES.md`, `FIX_DESPACHO.md`, `REV_COHERENCIA.md`) se usaron solo como contexto y este informe no repite los bugs ya corregidos.
