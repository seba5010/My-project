# PRUEBA MANUAL DUENO — 20 minutos en `02_Restaurant`

Objetivo: verificar manualmente (en el editor, **sin ejecutar Unity desde esta prueba**) los cambios fechados el 2026-12-21 descritos en `Reports/L4_12/AGY/FIX_SERVICIO.md`, `FIX_GUARDADO.md`, `FIX_GUARDADO2.md`, `FIX_DECISIONES.md`, `FIX_TUTORIAL.md` y `FIX_HOY3.md`.

Cada punto indica: **Qué hacer** (acción concreta en la escena `02_Restaurant`) y **Debería pasar** (comportamiento esperado). Los puntos marcados como *pendiente* reflejan hallazgos que el reporte deja sin implementar o con verificación pendiente.

---

## Tutorial

- [ ] **Paso H-01 con variante congelada (tomate).** Qué hacer: Iniciar la primera sesión en `02_Restaurant` y comprar el tomate de nivel 1 por el teléfono (Directo). Debería pasar: el tomate tiene la variante `ing_tomate_congelado`; la normalización de `InventoryManager` conserva el estado congelado; tanto `ExecuteOrder` como `ExecuteCheckoutCart` guardan el ID transportado, mientras el recibo anuncia el solicitado.

- [ ] **Notificación de entrega del pedido.** Qué hacer: Comprar un producto por Directo (y otro por Paquete, a retirar en Paquetes) y comprobar qué sucede al completarse la entrega. Debería pasar: `PhoneShopService.NotifyDeliveredIngredients` emite `GameEvents.OnPhoneShopDelivered` con el ID transportado y la cantidad tras el guardado exitoso, solo para el pedido entregado; `TutorialManager` escucha esa entrega, comprueba cantidad y existencias, y conserva las condiciones del paso 0 activo y el huerto bloqueado; `OnPhoneShopPurchased` conserva el ID solicitado que valida `FirstSessionSoloRestaurantePlayModeRunner`; las misiones reciben el ID base.

- [ ] **Sufijos de ingredientes.** Qué hacer: Comprar el tomate (variante `_congelado`) y la papa. Debería pasar: ambos sufijos, `_congelado` y `_congelada`, miden 10 caracteres incluido el guion bajo (sin recorte residual); la papa se traduce explícitamente a `ing_potato`.

- [ ] **M-02: Directo vs Paquete.** Qué hacer: En el tutorial, avanzar al paso M-02 (la tienda). Debería pasar: el paso inicial explica que Directo permite avanzar al instante y Paquete requiere esperar 2 minutos y retirar en Paquetes; se conservan la elección, los precios y los tiempos.

- [ ] **M-01 y atajos del tutorial.** Qué hacer: Con el tutorial en marcha, verificar que la escena no selecciona un primer botón y que el panel carece de atajos; probar los atajos de teclado/mando. Debería pasar: `TutorialUI` reutiliza los clics de los botones; en escritorio muestra las combinaciones (Siguiente o Finalizar: N / X, botón oeste; Avanzar en los dos pasos informativos: Submit, Enter / A, botón sur; Saltar: Retroceso / LB); los atajos respetan `UIInputFocusGuard`, teléfono, pausa, panel de cocina, diálogo del ayudante y visibilidad, y se ignora el fotograma en que se muestra un paso.

- [ ] **Paso L-01.** Qué hacer: Comprobar el HUD antes de abrir el servicio. Debería pasar: se consulta `RestaurantOperatingManager.State` al construir el mensaje y se omite CERRADO cuando ya está abierto.

- [ ] **Paso L-05 (propina).** Qué hacer: Poner el tutorial en el paso L-05 y terminar el pedido del cliente. Debería pasar: la propina arranca en zero, la concede según condiciones, el mensaje confirma el cobro; al abreviar se eliminó la sugerencia de un huerto potencialmente bloqueado de L-02.

- [ ] **Paso L-06 (story_01_abrir).** Qué hacer: Consultar `QuestManager.AreUnlockRequirementsMet` en el paso L-06. Debería pasar: bloquea `story_01_abrir` durante el tutorial; el mensaje indica buscarla al terminar.

- [ ] **Paso L-07 (saltar).** Qué hacer: En el paso L-07, pulsar el atajo de saltar. Debería pasar: saltar mide 90 × 26; ambos botones tienen altura mínima de 52 unidades, ampliada según la escala del Canvas para alcanzar 44 píxeles; se mantiene la confirmación.

- [ ] **Paso L-09.** Qué hacer: En el último paso del tutorial, pulsar NextStepFromButton. Debería pasar: la etiqueta ahora dice Finalizar y `NextStepFromButton` termina el tutorial en el último paso.

## Compra por teléfono (Directo y Paquete)

- [ ] **Compra por Directo.** Qué hacer: Comprar un producto por el teléfono usando la opción Directo. Debería pasar: Directo permite avanzar al instante; se conservan precios y tiempos.

- [ ] **Compra por Paquete.** Qué hacer: Comprar un producto por el teléfono usando la opción Paquete (el carrito informa los 120 segundos). Debería pasar: Paquete requiere esperar 2 minutos y retirar en Paquetes.

## Ayudante y entregas

- [ ] **Ayudante con plato en mano.** Qué hacer: Tener al ayudante con un plato en la mano (`worker.carryingDish == null` pero `CarriedDish != null` en el actor trabajador) y provocar que falle `CollectRoutine` o `ServeTableRoutine`. Debería pasar: en `KitchenActor.FinishTask()`, el plato se transfiere a `worker.carryingDish`, se limpia `CarriedDish` y se libera el control de cocina al ayudante (`worker.SetKitchenControl(false)`), para que `WorkerThinkRoutine` ejecute `ReturnDishRoutine()`.

- [ ] **Mise en Place sin doble consumo.** Qué hacer: En una estación con falta de ingredientes para una etapa de cocina (`RequestCook`) o de elaboración (`RequestAppliance`), ejecutar la etapa de Mise en Place. Debería pasar: no se consumen ingredientes antes de `RequestCook`/`RequestAppliance`; el descuento único se hace en `CommitCooking` o `Commit`.

- [ ] **Interact del cliente con el ayudante ocupado.** Qué hacer: Mientras el actor del ayudante está ocupado (`IsBusy == true`, p. ej. en medio de `ServeTableRoutine`), el cliente ejecuta `Interact()` sobre el plato en la mano del actor. Debería pasar: no se toma el plato (`actor.CarriedDish`) desde `Interact()`; se exige `!actor.IsBusy` antes de entregar el plato directamente.

- [ ] **Bucle de recogida/devolución.** Qué hacer: Dejar `pendingDinerOrders` vacío y ejecutar la búsqueda de órdenes de entrega (mostrador ↔ mesa). Debería pasar: la rama `else if` de `FindMatchingOrderAndDish` exige además `table.currentCustomer != null` y estado `CustomerState.WaitingForFood`; `IsDeliveryOrderStillValid` valida el pedido a nivel de mesa cuando `order == null` (pedido de mesa presente, `servedDish == null`, estado `WaitingFood`/`Occupied` y cliente en `WaitingForFood`), sin ciclo infinito.

- [ ] **Mesa sin pedido pendiente.** Qué hacer: Intentar colocar un plato en una mesa sin pedido pendiente coincidente (`Table.PlaceDish`). Debería pasar: `PlaceDish` retorna `false` y `ReceiveDishFrom` no asigna `personalDish` ni cambia a `Eating`.

## Paciencia y máximo 2 clientes (niveles 1-2)

- [ ] **SpawnLimit en niveles 1 y 2.** Qué hacer: Con el restaurante en nivel 1 y en nivel 2, observar la admisión de clientes individuales o grupos. Debería pasar: `SpawnLimit` limita la entrada a dos clientes, respetando límites configurados más bajos; sin gestor de progresión se usa nivel 1; desde nivel 3 rige el máximo configurado.

- [ ] **Desgaste de paciencia.** Qué hacer: Dejar un cliente trabajando en su pedido y observar la paciencia en marcha. Debería pasar: `AdvancePatience` aplica factor 0.6 al desgaste mientras se trabaja en el pedido y 1.0 el resto del tiempo; con delta escalado cero tampoco avanza el intervalo de consulta.

- [ ] **IsOrderInProgress.** Qué hacer: Con registros activos de cocina o personal. Debería pasar: consulta cada 0.25 segundos de juego los registros activos, sin buscar objetos en la escena.

## Pausa que silencia música

- [ ] **Abrir el menú de pausa.** Qué hacer: Poner música de fondo o Radio Elqui reproduciéndose y abrir el menú de pausa. Debería pasar: `UI/PauseMenuUI` y `Phone/CustomRadioManager` pausan las fuentes activas mediante `Pause` y las reanudan con `UnPause` al continuar.

- [ ] **Pausa manual de Radio Elqui y apertura del teléfono.** Qué hacer: Con Radio Elqui sonando, usar la pausa manual de la radio y abrir el teléfono. Debería pasar: la pausa manual de Radio Elqui se conserva; la señal de pausa proviene del menú de pausa, independientemente de `Time.timeScale`, por lo que abrir el teléfono no activa esta pausa.

- [ ] **Descarga que termina durante la pausa.** Qué hacer: Poner una descarga en cola y pausar; esperar a que la descarga termine. Debería pasar: si termina una descarga, se difiere su reproducción hasta continuar; también se difiere el retorno de la música de fondo si se cancela la cola durante la pausa.

- [ ] **Congelación en pausa (cocina, electrodomésticos y paciencia).** Qué hacer: Con un horno/parrilla en cocina (`CookingStation`) y un electrodoméstico en elaboración (`ApplianceWorkstation`) con tiempos activos, abrir el menú de pausa (y luego quitarlo). Debería pasar: al pausar/segundo plano no se avanza el tiempo ni se queman platos; al continuar, la cocina, la paciencia de los clientes y los electrodomésticos permanecen congelados (solo se reinicia `kitchenPauseTimestamp`).

## Guardar y cargar a mitad de servicio

- [ ] **Comensal esperando al guardar.** Qué hacer: Tener un comensal esperando por comida (`CustomerState.WaitingForFood`) en una mesa con silla, y guardar/cargar (o salir y volver). Debería pasar: al cargar, el comensal se restaura en su silla con pose sentada y `sortingOrder` recalculado (`ResumeWaiting` invoca `UpdateSeatedSortingOrder()` y `EnterSeatedPose()`).

- [ ] **Rehidratación de PreservationManager.** Qué hacer: Con porciones en el congelador (`coldStorage`, `storedDishes`) y temporizadores de perecibilidad activos, guardar y cargar. Debería pasar: `PreservationManager` se rehidrata desde el save (`HandleSaveLoaded` / `LoadColdStorageFromSaveData`) y emite `GameEvents.TriggerColdStorageUpdated()`; en nueva partida `ResetForNewGame()` limpia `checkTimer`, `coldStorage`, `storedDishes` y `activePerishableTimers`.

- [ ] **Rehidratación de EconomyManager.** Qué hacer: Con monedas y reputación distintas en memoria, guardar y cargar. Debería pasar: se rehidratan `coins` y `reputation`, se reinician contadores en memoria (`ResetAccounting()`, `lastSpendSource`, `lastSpendAmount`) y emiten `OnCoinsChanged` y `OnReputationChanged`; en nueva partida `RestoreReputationSnapshot` restaura la reputación.

- [ ] **RestoreFromSave de BuildManager.** Qué hacer: Con mobiliario colocado, una mesa en estado `Eating` sin comensal y una restauración parcial/abortada del save. Debería pasar: `RestoreFromSave` no congelar la persistencia (adopta el mobiliario de escena cuando `hasSavedFurnitureLayout` es true con snapshot vacío), y al finalizar `RestoreDinersAtTables` se invoca `ConvertOrphanedEatingTablesToDirty` para marcar las mesas en `Eating` sin comensal como sueltas limpiables.

- [ ] **Objeto en movimiento al pausar.** Qué hacer: Colocar un mueble en movimiento (arrastrándolo o seleccionándolo para moverlo) y pausar la aplicación (segundo plano) o usar el menú de pausa. Debería pasar: se invoca `buildMgr.CancelSelection()` antes de `SaveGame()` cuando `IsMovingExistingObject` es true, devolviendo el mueble, soportes y sillas a su última colocación confirmada.

- [ ] **Platos vencidos en el mostrador.** Qué hacer: Poner un plato vencido (caducado) en el mostrador sin reserva. Debería pasar: el plato se destruye y se muestra el aviso `ShowWarning($"¡{nombre} venció en mostrador!")`; los platos vencidos se descartan sin reembolsar ingredientes.

- [ ] **Electrodoméstico en elaboración con ausencia.** Qué hacer: Tener un electrodoméstico (CraftingStation) con un producto en elaboración y ausencia positiva, y guardar/cargar. Debería pasar: `CraftingManager.RestoreStationFromSave` resta la ausencia al tiempo restante y aplica solo el excedente a la edad del producto listo; `ApplianceWorkstation` avanza con tiempo escalado y guarda `remainingSeconds` y `hasRemainingSeconds`; la lista reconstruida se marca con `CookingRules.MarkLiveSnapshot`.

## Congelador y microondas

- [ ] **Microondas con operación ThawDish.** Qué hacer: Colocar un plato listo en el microondas y usar la operación `ThawDish`. Debería pasar: la operación busca el `storageID` al validar y al confirmar, llama a `BeginThawPreparedDish` y libera el aparato; la porción permanece almacenada durante los 60 s de descongelación; al pasar a `Chilled`, una nueva consulta del catálogo permite recalentarla.

- [ ] **Congelador con mostrador lleno.** Qué hacer: Tener el mostrador lleno y un portador con una porción apta (`CanBeStored()`), y guardarla en el congelador. Debería pasar: el portador puede guardar su propia porción apta directamente, sin reservarla en el mesón; `CanBeStored()` se comprueba al ofrecer, reservar, retirar y confirmar; el retiro libera primero la reserva propia; si falla o se cancela el traslado, `FinishTask` recupera la porción en el mostrador (con desborde si corresponde); sin mostrador activo, el portador conserva el plato apto.

- [ ] **Ayudante con congelador lleno.** Qué hacer: Con el mostrador lleno y el portador con una porción apta, activar el comportamiento del ayudante al intentar conservar el plato. Debería pasar: el ayudante hace como máximo tres intentos de devolución, con dos esperas de un segundo; si sigue lleno y no puede conservar el plato apto, usa el desborde del mostrador.

- [ ] **Platos caducados en el congelador/mostrador.** Qué hacer: Poner platos caducados (con caducidad de frío o de descongelación) en el congelador o en el mostrador. Debería pasar: se descartan sin reembolsar ingredientes; se distinguen caducidad de frío o de descongelación.

---

## Pendientes conocidos (según el reporte)

- [ ] **L-03: falta comprobación visual.** Qué hacer: En el paso L-03 del tutorial, comprobar en una ventana de ancho reducido que el panel superior mide la altura de la instrucción y las etiquetas, y coloca los botones debajo. Debería pasar: según the reporte, falta esta comprobación visual (riesgo plausible por altura fija y truncado de uGUI).

- [ ] **Hallazgo 5: pérdida de comensales en estados intermedios.** Qué hacer: Guardar/cargar a mitad de servicio con comensales en estados intermedios y grupos. Debería pasar: según el reporte, queda sin implementar (decisión pendiente del dueño).

- [ ] **L-08: acceso a la ciudad.** Qué hacer: Comprobar que al terminar el tutorial el acceso a la ciudad sigue bloqueado. Debería pasar: `RestaurantExitDoorTrigger` comprueba primero el tutorial y después el acceso a la ciudad; `CityAccessConfig` usa Bloqueada por defecto; terminar el tutorial no garantiza acceso a Vicuña (redacción por decidir).

- [ ] **L-04: primer ayudante.** Qué hacer: Contratar el primer ayudante desde el tutorial (L-04). Debería pasar: `ChileEconomyPrices` configura 29.300 CLP de incorporación y `HelperIntroDialogUI.TryHireHelper` registra y reconcilia al ayudante sin descontar ese costo; queda decidir si el primero es gratuito o debe cobrarse.

- [ ] **Saturación de AddItem.** Qué hacer: Comprar con cantidad real más de la disponible. Debería pasar: según el reporte, la sobrecarga de `AddItem` con cantidad real puede ingresar una parte antes de devolver una cantidad insuficiente; el carrito sigue usando sobrecarga sin cantidad real; queda para la revisión de transacciones.
