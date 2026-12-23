# QA del Restaurante — Orden (A), Flujo de Juego (B) y Primer Arranque (C)

- **Proyecto**: Villa del Chef (`D:\escritorio\juego creado\My project`)
- **Fecha**: 2026-12-18
- **Modalidad**: Auditoría de solo lectura sobre código, assets y escenas serializadas. **No se ejecutó Unity, ni Play Mode, ni Edit Mode, ni git, ni shell.** Los hallazgos son estáticos y verificables con las evidencias citadas; lo no comprobado en ejecución se marca **SOSPECHA**.
- **Único archivo escrito**: `Reports/L4_12/AGY/QA_RESTAURANTE.md`.
- **Referencias normativas**: `AGENTS.md` regla 13 (R15 cocina 16×6), regla 16 (R18), regla 31 (R37), sección 4.6 (capacidad de mesas), `Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt` (comedor de 4 mesas humildes `table_wood` + sillas `chair_wood`, que prevalece sobre las 5 mesas blancas de R13.8).

---

## Resumen de hallazgos

| ID | Área | Severidad | Título | Evidencia clave |
|---|---|---|---|---|
| **B-01** | B / C | **GRAVE** | El restaurante inicia CERRADO en cada sesión y el paso 2 del tutorial exige un cliente que pague, sin indicar nunca que debe abrirse el restaurante | `RestaurantOperatingManager.cs:20,57-69`; `SaveManager.cs:417-421`; `CustomerManager.cs:227-238,352-357`; `TutorialManager.cs:148-152,218-219`; `TutorialUI.cs:420-433` |
| **C-01** | C | **GRAVE** | La flecha del paso 2 ("Servicio al Comensal") apunta al Mostrador de Despacho (`DeliveryCounter`) con "¡DESPACHO!", pero el mostrador no sirve mesas: abre la UI de conservación en frío | `TutorialTargetIndicator.cs:253-264`; `DeliveryCounter.cs:19-38`; `Table.cs:116-120`; `KitchenActor.cs:185-217` |
| **C-02** | C | **GRAVE** | El paso 1 avanza al iniciar la cocción de **cualquier** receta, incluidas recetas de preparación con `outputIngredient` (no producen plato), dejando el paso 2 pidiendo "el plato" que nunca existió | `CookingStation.cs:305`; `TutorialManager.cs:128-132,219`; `prep_cocer_ing_meat.asset:33,37`; `KitchenActor.cs:163-171` |
| **C-03** | C | **MENOR** | El paso 0 avanza con compras del teléfono en modalidad **Paquete** aunque el ingrediente aún no llega al inventario (120 s de espera) | `TutorialManager.cs:122-126`; `PhoneShopService.cs:163-169,189-190`; `PhoneShopService.cs:305-306,338` |
| **A-01** | A | **MENOR** | Cuatro `FurnitureSO` de estaciones/parcela no tienen sprites direccionales (`spriteFront/Back/Sides = 0`); `GetDirectionalSprite` cae a `shopIcon`, incumpliendo el contrato de 3 variantes de la sección 4.7 | `Resources/Furniture/stove_01.asset:43-46`; `station_fregadero.asset:43-46`; `station_refrigerador.asset:39-42`; `crop_plot.asset:24-27`; `FurnitureSO.cs:96-122` |
| **A-02** | A | **MENOR** | `KitchenLayoutPlan.StarterFurnitureIDs` incluye `station_prensalactea` y `station_marmitadulce`, que no existen en los 14 slots R15 ni en la escena | `KitchenLayoutPlan.cs:78-85` vs `46-71` |

**No se confirmó ningún hallazgo BLOQUEANTE.** B-01 es GRAVE y no BLOQUEANTE porque existen dos salidas verificables: pulsar el botón superior de estado "CERRADO" (abre el restaurante) o pulsar "Saltar" en el panel del tutorial. El flujo de juego con el restaurante abierto, el ciclo de cocina/entrega/cobro/propina y la liberación de reservas no mostraron defectos estáticos adicionales.

---

## A. Orden del Restaurante (Layout)

### A.1 Cocina 16×6 — conformidad con R15

Verificado en `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:46-71` (14 slots), en la escena serializada `Assets/_Projet/Scenes/02_Restaurant.unity` y en el reparador `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:722-1054`:

| Zona R15 | Slot / ID | Celda | Plan | Escena |
|---|---|---|---|---|
| Cocción (rojo) | Especiero bajo (no interactivo) | (8,1) | No es slot de estación | Nota de zonificación R15 (decorativo) |
| Cocción | `stove_01` — Cocina a Gas | (9,1) 2×1 | `KitchenLayoutPlan.cs:49` | `Station_Cocina a Gas` (`02_Restaurant.unity:17648`) |
| Cocción | `station_freidora` — Freidora Profesional | (11,1) 1×1 | `:50` | `Station_Freidora Profesional` (`:31428`) |
| Cocción | `grill_01` — Parrilla de Hierro | (12,1) 2×1 | `:51` | `Station_Parrilla de Hierro` (`:32269`) |
| Cocción | `station_horno_industrial` — Horno Industrial | (15,1) 2×1 | `:52` | `Station_Horno Industrial` (`:27019`) |
| Cocción | `station_horno` — Horno a la Piedra | (17,1) 2×1 | `:53` | `Station_Horno a la Piedra` (`:4481`) |
| Emplatado/Despacho (morado) | `counter_delivery` — Mostrador de Despacho | (20,1) 3×1 | `:56` | `DeliveryCounter` en escena |
| Lavado (azul) | `station_fregadero` — Fregadero Doble | (9,5) 2×1 | `:59` | `Station_Fregadero Doble` (`:3840`) |
| Lavado | `station_procesador` — Procesador Culinario | (11,5) 1×1 | `:60` | `CraftingStation_Procesador Culinario` (`:28314`) |
| Preparación (verde) | `station_mesaamasado` — Mesa de Amasado | (14,5) 2×1 | `:63` | `CraftingStation_Mesa de Amasado` (`:6078`) |
| Preparación | `kitchen_worktop` — Mesa de Preparación | (16,5) 2×1 | `:64` | `Station_Mesa de Preparacion` (`:5473`) |
| Almacenamiento (amarillo) | `station_congelador` — Arcón Congelador | (18,5) 1×1 | `:67` | `Station_Arcón Congelador` (`:13043`) |
| Almacenamiento | `station_refrigerador` — Refrigerador Alto | (19,5) 2×1 | `:68` | `Station_Refrigerador Alto` (`:19796`) |
| Almacenamiento | `station_molino` — Molino de Grano | (21,5) 1×1 | `:69` | `CraftingStation_Molino de Grano` (`:24962`) |
| Almacenamiento | `station_microondas` — Microondas Gourmet | (22,5) 1×1 | `:70` | `Station_Microondas Gourmet` (`:29433`) |

- **Pasillo central `y = 2..4`**: ningún slot del plan ocupa esas filas (`KitchenLayoutPlan.cs:10,41,46-71`). Verificado también en la disposición serializada de la escena.
- **Puerta interior (13,6) y acceso (13,5)**: libres. `DiningLayoutPlan.KitchenDoorCell = (13,6)` y `KitchenDoorApproach = (13,7)` (`DiningLayoutPlan.cs:35-38`), y ningún slot de cocina usa `x = 13` en `y = 5` (`KitchenLayoutPlan.cs:59-70`). La puerta de cocina serializada es `Door_Kitchen` (`02_Restaurant.unity:27742`).
- **Generador de escena**: `RepairRestaurantSceneStations` (`RestaurantSceneSetupEditor.cs:722-1054`) obtiene todas las posiciones con `KitchenLayoutPlan.PositionOf(...)` (`:759,775,791,807,823,858,876,900,914,933,957,966,980,995`) y al final llama `ApplyDiningPlan(...)` (`:1050-1051`). `ApplyDiningPlan` consume `DiningLayoutPlan.Tables/Chairs/Decorations` (`:2456-2510`). No se encontró una ruta de generación que contradiga los planes.
- **No hay estación sin sprite visible en escena**: el `SpriteRenderer` fuente de las estaciones está desactivado (`m_Enabled: 0`) y `KitchenFurniturePresentation` clona la vista con el icono/`shopIcon` de respaldo; el defecto de metadatos se registra en **A-01** sin afirmar invisibilidad en partida.

### A.2 Comedor — conformidad con la decisión del dueño (2026-12-17)

Verificado en `Assets/_Projet/Scripts/Building/DiningLayoutPlan.cs` y en la escena:

- 4 mesas `table_wood` de 2×2 en `(11,9)`, `(19,9)`, `(11,12)` y `(19,12)` (`DiningLayoutPlan.cs:166-169`; serializadas como `Table_*` en `02_Restaurant.unity` con gridPos coincidente).
- 16 sillas `chair_wood` (4 por mesa, una casilla de holgura respecto al muro) (`DiningLayoutPlan.cs:182-203`; 16 nodos de silla serializados en escena).
- Umbral de entrada `EntranceThreshold = (14..17, 15)` y punto de aparición/retiro de clientes `(16,15)` (`DiningLayoutPlan.cs:40-44`); `Entrance_DoubleDoors` serializado en `02_Restaurant.unity:2414`. La fila `y = 15` está libre de mobiliario (solo planters en `(8,15)` y `(23,15)`), y las sillas más al norte están en `y = 14`.
- Decoración de muros y planters en esquinas (`DiningLayoutPlan.cs:213-222`) sin bloquear el eje de servicio `x = 13` ni el umbral.
- **Veredicto**: cumple la decisión del dueño y la sección 4.6 (mesas humildes iniciales). No se encontraron mesas de mantel blanco ni mesa de caoba en el arranque serializado.

### A.3 Hallazgos de layout

#### A-01 — MENOR — Sprites direccionales ausentes en 4 `FurnitureSO` (solo respaldo `shopIcon`)

- **Evidencia**:
  - `Assets/_Projet/Resources/Furniture/stove_01.asset:43-46` (`spriteFront/Back/SideRight/SideLeft: {fileID: 0}`).
  - `Assets/_Projet/Resources/Furniture/station_fregadero.asset:43-46` (ídem).
  - `Assets/_Projet/Resources/Furniture/station_refrigerador.asset:39-42` (ídem).
  - `Assets/_Projet/Resources/Furniture/crop_plot.asset:24-27` (ídem).
  - `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs:96-122`: `GetDirectionalSprite` cae al `shopIcon` cuando faltan las variantes (`:120-121`).
- **Reproducción (estática)**: abrir cualquiera de esos `.asset` e inspeccionar los cuatro campos de sprite; o consultar `GetDirectionalSprite(0/90/180/270)` en el catálogo/construcción. Para `stove_01`, `station_fregadero` y `station_refrigerador` (estaciones de cocina iniciales) no existe `spriteFront`, `_back`, `_sideRight` ni `_sideLeft`.
- **Impacto**: no deja el objeto invisible en la escena inicial (la vista se genera con `KitchenFurniturePresentation`/`shopIcon`), pero incumple el contrato de la sección 4.7 ("todo mueble o estación debe contar con 3 variantes `[nombre].png`, `_back.png`, `_side...`") y provoca que una hipotética rotación visual 90°/180°/270° use el icono de tienda sin orientación real.
- **Propuesta de corrección**: asignar en esos cuatro `.asset` los sprites direccionales ya existentes en `Art/Furniture/Kitchen/Stations/` (o generar `_back` y `_side` con el pipeline de arte) y añadir una prueba de contrato que recorra `Resources/Furniture/*.asset` y exija `spriteFront != null` para estaciones iniciales.

#### A-02 — MENOR — `StarterFurnitureIDs` incluye dos estaciones que no están en el plan R15

- **Evidencia**: `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:78-85` enumera 16 IDs: los 14 slots de `Slots` (`:46-71`) más `"station_prensalactea"` y `"station_marmitadulce"` (`:84`). Esas dos estaciones no tienen slot en `KitchenLayoutPlan.Slots` ni aparecen como estaciones serializadas en `02_Restaurant.unity` (solo existen como `FurnitureSO` de catálogo/compra, p. ej. `BuildManager.cs:1257-1258`).
- **Reproducción (estática)**: `KitchenLayoutPlan.IsStarterFurniture("station_prensalactea")` y `("station_marmitadulce")` devuelven `true`, pese a que no forman parte del plano de arranque R15.
- **Impacto**: actualmente `IsStarterFurniture` no tiene llamadores en el código de producción (búsqueda en `Assets/_Projet`), por lo que el impacto es de consistencia de datos; cualquier sistema futuro (catálogo, validación de arranque, migración) que filtre "mobiliario inicial" incluiría dos estaciones no canónicas.
- **Propuesta de corrección**: retirar ambos IDs de `StarterFurnitureIDs` (o moverlos a una lista separada de estaciones de catálogo) y añadir aserción de que `StarterFurnitureIDs` sea subconjunto exacto de `Slots.Select(s => s.id)`.

---

## B. Flujo de Juego

### B.1 Trazado extremo a extremo verificado (estático)

| Etapa | Mecánica verificada | Evidencia | Estado |
|---|---|---|---|
| Llegada | `CustomerManager.SpawnLoop` admite clientes solo si `RestaurantOperatingManager.IsOpen` y hay mesas/sillas libres; `CanAdmitCustomers` repite el chequeo. Aparición en el umbral interior `(16,15)` | `CustomerManager.cs:227-238,265-273,352-357`; `DiningLayoutPlan.cs:40-44` | OK salvo compuerta de apertura (B-01) |
| Asignación mesa/silla | `HasAvailableChair()` recorre `BuildManager.activeFurniture`; reserva de mesa/silla, liberación atómica en `CancelCustomerReservation`/`CancelPartyReservation` sin tocar mesas sucias | `CustomerManager.cs:265-273`; `Table.cs:769-831` | OK |
| Toma de orden | El cliente elige receta con `SelectDishFromMenu` (prioridad: platos en mostrador → recetas con ingredientes en inventario → preferencias → fallback), confirma automáticamente a los 25 s si el jugador no toma la orden; `Table.RegisterDinerOrder` registra la orden en `pendingDinerOrders` | `CustomerController.cs:1979-2059,1380-1383`; `Table.cs:853-881`; `Table.cs:112-114` | OK |
| Cocción | `KitchenActor.RequestCook`/`PrepareRoutine` (pasos manuales para el jugador, `CommitCooking` consume ingredientes y valida estación/receta/nivel) | `KitchenActor.cs:104-143`; `CookingStation.cs:290-306` | OK |
| Retiro y despacho | `RequestCollect`/`CollectRoutine`: si `outputIngredient == null` toma el plato, camina al `DeliveryCounter` y lo deposita (`DepositKitchenDish`); si es ingrediente preparado, va al inventario | `KitchenActor.cs:144-183`; `CookingStation.cs:312-319` | OK |
| Servicio en mesa | Tocar la mesa con pedidos sin servir llama `KitchenActor.RequestServeTable`: exige acceso al mostrador y a la mesa, orden `WaitingForFood` del cliente sentado en esa mesa, plato cocido compatible y no reservado; reserva orden+plato, retira el plato del mostrador, camina a la mesa, `ReceiveDish`, `FulfillDinerOrder`, `TriggerDishDelivered`; en `finally` libera reservas | `Table.cs:96-121,116-120`; `KitchenActor.cs:185-261,263-273`; `Table.cs:895-926` | OK |
| Pago/propina/salida | Al terminar de comer, el bloque de pago registra ingreso (`RecordServiceIncome`), XP, reputación, maestría, propina, muestra oro flotante, dispara `TriggerCustomerServed(this, true)`, `TriggerQuestProgressMade(ServeCustomers)` y `LeaveRestaurantRoutine` | `CustomerController.cs:1630-1703,1729` | OK |
| Cliente insatisfecho / timeout | Al agotarse la paciencia (`AdvancePatience`), guarda platos no reservados en frío (`StoreUnclaimedDishesForRecipe`), penaliza reputación, dispara `TriggerCustomerServed(this,false)` y se retira | `CustomerController.cs:1412-1446,1759-1775`; `DeliveryCounter.cs:65-84` | OK |
| Limpieza de mesa | Tocar mesa `Dirty`/`needsCleaning` llama `FinishCleaning()` y muestra "¡Mesa limpia!" | `Table.cs:101-111` | OK |
| Ayudante | `WorkerController.ReleaseReservations` limpia plato/orden reservados, `isCleaningReserved` e `isOrderTakingReserved`, cancela tarea de cocina (`KitchenActor.CancelTask`) y maneja el plato en mano; `FinishTask` libera reservas de mostrador/estación/appliance | `WorkerController.cs:191-234`; `KitchenActor.cs:449-469` | OK (cumple R19) |
| Eventos y suscripciones | Todos los disparadores de `GameEvents` pasan por `SafeInvokeAction` (try/catch por suscriptor); `SaveManager.NotifyLoadGame`/`NotifySaveGame` recorren `GetInvocationList`; `TutorialManager`, `CustomerManager`, `RecipeManager` y `RestaurantOperatingManager` se desuscriben en `OnDestroy`/`OnDisable` | `GameEvents.cs:9-53,78`; `SaveManager.cs:428-462`; `TutorialManager.cs:154-165`; `CustomerManager.cs:169-174`; `RecipeManager.cs:54-61`; `RestaurantOperatingManager.cs:42-50` | OK |

No se encontraron suscripciones huérfanas, esperas infinitas (los timeouts de cocina/paciencia y `WalkTo` tienen límite) ni mesas que queden permanentemente bloqueadas tras cancelación/reserva en el código revisado. La estancia del cliente en el mostrador de despacho no existe: el mostrador es solo depósito/conservación, lo cual es coherente con el flujo de servicio por mesa, pero contradice la flecha del tutorial (C-01).

### B.2 Hallazgo transversal de flujo

#### B-01 — GRAVE — La sesión siempre arranca con el restaurante CERRADO y el tutorial exige un cliente que pague sin indicar cómo abrirlo

- **Evidencia**:
  - Estado serializado de escena: `isOpen: 0` en `Assets/_Projet/Scenes/02_Restaurant.unity:14745`.
  - `SaveManager.ApplySessionLoadPolicy` fuerza `data.restaurantOpen = false` en cada carga (también en carga de backup) y se invoca en ambas rutas de carga: `SaveManager.cs:417-421,357,386`.
  - `StartNewGame` fija `restaurantOpen = false` (`SaveManager.cs:1114`); `CreateDefaultSave` también (`:1132`); al completar el prólogo, `PrologueController` fija `restaurantOpen = false` con el comentario "REGLA OFICIAL: El restaurante inicia CERRADO tras el prólogo" (`Assets/_Projet/Scripts/UI/PrologueController.cs:563`).
  - `RestaurantOperatingManager.Start` carga el valor guardado y queda en `Closed` (`Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:20,57-69`); no existe auto-apertura en código de juego. El único camino de apertura en gameplay es el botón superior de estado: `HUDController` enlaza `openCloseButton` a `OnOpenCloseClicked` → `ToggleOperatingState()` (`Assets/_Projet/Scripts/UI/HUDController.cs:127-131,506-521`) y el botón se reubica en la barra superior (`Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:71,151-163`), mostrando texto "CERRADO" (`HUDController.cs:550-563`).
  - Sin apertura no aparecen clientes: `CustomerManager.SpawnLoop` exige `isOpen` (`CustomerManager.cs:227-238`) y `CanAdmitCustomers` exige `RestaurantOperatingManager.Instance.IsOpen` (`:352-357`).
  - El paso 2 (`ServeCustomer`) del tutorial solo avanza cuando llega `OnCustomerServed` con `satisfied == true` (`Assets/_Projet/Scripts/Managers/TutorialManager.cs:134-137,148-152`), evento que se dispara únicamente al cobrar el pago (`Assets/_Projet/Scripts/Customers/CustomerController.cs:1702`). Su mensaje no menciona abrir el restaurante: "¡En cocción! Cuando esté listo, retira el plato y sírvelo en la mesa. El tutorial avanzará cuando el cliente pague." (`TutorialManager.cs:218-219`).
  - En los pasos 0, 1 y 2 el botón "Siguiente" está oculto (`Assets/_Projet/Scripts/UI/TutorialUI.cs:420-428`); solo queda el botón "Saltar" visible (`:430-433`, lógica en `:384-401`). La salida a Vicuña está bloqueada hasta completar el tutorial (`Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:19`, mensaje "Termina el tutorial para salir a Vicuña").
- **Reproducción paso a paso (primera partida, siguiendo solo el tutorial)**:
  1. Iniciar nueva partida desde `00_Boot` → menú → prólogo → entrar a `02_Restaurant`.
  2. Completar el paso 0 comprando en la tienda del teléfono (avanza a "Cocina el Plato").
  3. Cocinar en la Cocina a Gas como indica el paso 1 (avanza a "Servicio al Comensal").
  4. El panel dice "retira el plato y sírvelo en la mesa… El tutorial avanzará cuando el cliente pague", pero no hay clientes porque el restaurante inicia "CERRADO"; el botón "Siguiente" no existe en el paso y el mensaje no menciona el botón de estado de la barra superior.
  5. El jugador queda detenido hasta que descubra por azar el botón "CERRADO" de la barra superior o pulse "Saltar" (que completa el tutorial).
- **Causa raíz**: la política de inicio closed-by-design (persistencia + prólogo + escena) no está sincronizada con la condición de avance del paso 2 ni con el guion del tutorial.
- **Propuesta de corrección** (cualquiera de estas, preferentemente combinadas):
  1. Hacer que el paso 2 del tutorial indique explícitamente abrir el restaurante y resalte el botón de estado de la barra superior mientras `!RestaurantOperatingManager.Instance.IsOpen` (p. ej. cambiar el mensaje a "Abre el restaurante con el botón CERRADO de arriba para recibir clientes…" y apuntar la flecha al botón).
  2. Alternativa: auto-abrir el restaurante al entrar al paso 2 o al menos durante la primera sesión del tutorial, manteniendo el botón para cerrar.
  3. Añadir una prueba de flujo de primer arranque que verifique que el paso 2 es alcanzable y completable sin pulsar "Saltar".

---

## C. Primer Arranque y Tutorial

### C.1 Recorrido verificado del primer arranque

1. **`00_Boot` → `01_MainMenu` → Nueva partida**: `StartNewGame` (`SaveManager.cs:1099-1117`) crea partida con 250 000 CLP (`ChileEconomyPrices.cs:17`; `SaveManager.cs:1124`), `prologueCompleted=false`, `restaurantOpen=false`, nivel 1, tutorial en paso 0.
2. **Prólogo → `02_Restaurant`**: al entrar, `PrologueController` deja `restaurantOpen=false` (`PrologueController.cs:563`). `RestaurantBootstrap` entrega una sola vez el paquete inicial `ing_meat`, `ing_bread`, `ing_cheese`, `ing_strawberry`, `ing_potato` ×5 (`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:1088-1103`). La escena tiene `respectAuthoredWorldLayout: 1` (`02_Restaurant.unity:14732`), por lo que NO se ejecuta `RepairCanonicalSceneLayoutAtRuntime` (`RestaurantBootstrap.cs:1364-1369`).
3. **Paso 0 — "Tienda del teléfono"** (con `exp_crops` bloqueado): el panel indica comprar en el teléfono (`TutorialManager.cs:41-51,214-215`; `TutorialUI.cs:446`). La flecha se oculta en este paso cuando el huerto está bloqueado (`TutorialTargetIndicator.cs:198-203`). Cualquier compra dispara `OnPhoneShopPurchased` (`PhoneShopService.cs:190,338`) y avanza a paso 1 (`TutorialManager.cs:122-126,143-146`).
4. **Paso 1 — "Cocina el Plato"**: mensaje "toca la Cocina a Gas para preparar tu primer platillo" (`TutorialManager.cs:216-217`); flecha apunta a la primera `CookingStation` de tipo `Cocina` (`TutorialTargetIndicator.cs:229-251`). Cualquier `OnCookingStarted` avanza a paso 2 (`TutorialManager.cs:128-132`).
5. **Paso 2 — "Servicio al Comensal"**: requiere cobrar a un cliente (`TutorialManager.cs:148-152`), mensaje de servir en la mesa (`:218-219`), flecha al `DeliveryCounter` (`TutorialTargetIndicator.cs:253-264`). Aquí se materializan B-01, C-01 y C-02.
6. **Paso 3 "Ingredientes" y paso 4 "Misiones"**: muestran botón "Siguiente" (`TutorialUI.cs:420-428`); al avanzar se completa el tutorial con 50 monedas, 25 XP, recarga de misiones y guardado (`TutorialManager.cs:233-249`).
7. **Verificaciones negativas (lo que NO es bug)**:
   - Con 250 000 CLP iniciales, los ingredientes de nivel 1 del catálogo (precios unitarios del orden de 4–70 CLP) son asequibles; `PhoneShopService.GetCatalog` filtra por `IsPurchasable` y `ExecuteOrder` valida nivel y monedas (`PhoneShopService.cs:50-64,119-132`; `SaveManager.cs:1124`; `ChileEconomyPrices.cs:17`).
   - `RecipeManager.IsRecipeOrderable` excluye recetas bloqueadas, `hiddenInV1`, `outputIngredient != null` y recetas sin estación activa capaz (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:274-301`). Las recetas de nivel 1 que los clientes pueden pedir tienen todos sus ingredientes comprables en el catálogo o en el paquete inicial.
   - Los ingredientes que el teléfono entrega congelados (`GetFrozenDeliveryVariant`, `PhoneShopService.cs:66-96`) poseen variante `_congelado/_congelada` con `thawedVariant` enlazado, por lo que el microondas puede descongelarlos (`ApplianceWorkstation.cs:92-125`). No se halló una receta de nivel 1 pedible con ingredientes imposibles de obtener.
   - El fallback del cliente a "cualquier receta desbloqueada del menú" (`CustomerController.cs:2057-2058`) puede pedir recetas que el jugador aún no tiene en inventario, pero no es bloqueante: con el capital inicial puede comprarlas por teléfono; es una fricción de UX, no un bug confirmado.

### C.2 Hallazgos del tutorial

#### C-01 — GRAVE — La flecha del paso 2 apunta al Mostrador de Despacho y no a la mesa donde se sirve

- **Evidencia**:
  - `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:253-264`: para `TutorialStep.ServeCustomer` busca `FindAnyObjectByType<DeliveryCounter>()` y muestra la etiqueta **"¡DESPACHO!"**.
  - `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:19-38`: `DeliveryCounter.Interact()` solo (a) deposita un plato en la mano si el actor lo lleva, (b) si hay platos listos abre `PreservationUI.Instance.OpenTab(PreservationTab.Congelador)`, o (c) muestra "Mostrador despejado y limpio." **Nunca sirve a un cliente ni entrega un plato a una mesa.**
  - El servicio real ocurre al tocar la mesa con pedidos sin servir: `Table.cs:116-120` llama a `KitchenActor.RequestServeTable`, que toma el plato del mostrador y lo lleva a la mesa (`KitchenActor.cs:185-261`).
  - Además, al retirar un plato de la estación de cocción, `CollectRoutine` ya lo deja automáticamente en el `DeliveryCounter` (`KitchenActor.cs:144-183`), por lo que tras "retirar el plato" el jugador que siga la flecha "¡DESPACHO!" llegará al mostrador y abrirá la UI de Congelador en lugar de servir.
  - El texto del paso dice "sírvelo en la mesa" (`TutorialManager.cs:219`), contradiciendo la flecha.
- **Reproducción**: alcanzar el paso 2 del tutorial con un plato cocido depositado en el mostrador y un cliente esperando; seguir la flecha "¡DESPACHO!" y tocar el mostrador → se abre la interfaz de conservación en frío; el cliente no recibe comida y el tutorial no avanza. El avance solo ocurre si el jugador ignora la flecha y toca la mesa.
- **Propuesta de corrección**: en `TutorialTargetIndicator.UpdateTargetForStep` para `ServeCustomer`, buscar la `Table` con `HasUnservedOrders()`/`pendingDinerOrders` del cliente que espera (o el `CustomerController` en `WaitingForFood` con plato listo en el mostrador) y apuntar allí con etiqueta "¡SIRVE EN LA MESA!"; si el plato aún no está en el mostrador, apuntar primero a la mesa con pedido pendiente o a la estación lista. Alternativa complementaria: cambiar `DeliveryCounter.Interact` para que, con un cliente esperando y plato compatible, ofrezca servir; pero la corrección mínima y coherente con el flujo actual es corregir la flecha.

#### C-02 — GRAVE — El paso 1 avanza con recetas de preparación que no producen plato

- **Evidencia**:
  - `Assets/_Projet/Scripts/Managers/TutorialManager.cs:128-132`: `HandleCookingStarted` avanza de `CookFirstDish` a `ServeCustomer` sin inspeccionar estación ni receta.
  - `Assets/_Projet/Scripts/Cooking/CookingStation.cs:305`: `CommitCooking` dispara `GameEvents.TriggerCookingStarted(this, currentRecipe)` para **toda** receta, incluidas las de `outputIngredient != null`.
  - Recetas de preparación de nivel 1, automáticas y de la estación Cocina (`requiredStation: 0`), presentes en `Resources/Recipes/`:
    - `prep_cocer_ing_meat.asset:19,26,33,37` — "Preparar Vacuno Cocido de Olla", `outputIngredient` no nulo, `unlockLevel: 1`, 8 s.
    - `prep_cocer_ing_potato.asset:19,26,33,37` — "Preparar Papa Cocida de Olla", `outputIngredient` no nulo, `unlockLevel: 1`, 8 s.
    - También `prep_asar_ing_meat` (Parrilla), `prep_asar_ing_potato` (Parrilla), `prep_freir_ing_potato` (Freidora) tienen `outputIngredient`.
  - El inventario inicial contiene `ing_meat` y `ing_potato` ×5 (`RestaurantBootstrap.cs:1094,1098`), por lo que estas recetas son cocinables de inmediato sin compras adicionales.
  - Al retirar un resultado de preparación, `KitchenActor.CollectRoutine` (`KitchenActor.cs:163-171`) deposita el **ingrediente** en el inventario; nunca se crea un `DishInstance` ni se coloca un plato en el mostrador.
  - El paso 2 exige "retira el plato y sírvelo en la mesa" y el avance real requiere `OnCustomerServed(satisfied=true)` por pago (`TutorialManager.cs:148-152,219`; `CustomerController.cs:1702`), lo cual es imposible con el ingrediente preparado.
- **Reproducción**:
  1. En el paso 1 del tutorial, tocar la Cocina a Gas y elegir "Preparar Vacuno Cocido de Olla" o "Preparar Papa Cocida de Olla" (cocinables con el inventario inicial).
  2. Completar la cocción antes de que el jugador prepare un plato pleno.
  3. El tutorial salta al paso 2 con el mensaje de "retira el plato y sírvelo en la mesa"; al retirar, solo se suma un ingrediente al inventario. No hay plato que servir, aunque llegue a haber cliente y restaurante abierto; el jugador debe volver a comprar/cocinar un plato real sin que el tutorial lo indique.
- **Propuesta de corrección**: en `HandleCookingStarted`, avanzar solo si `recipe != null && recipe.outputIngredient == null` (plato emplatado) y, si se desea, la estación es la Cocina a Gas o cualquier estación que produzca platos; opcionalmente hacer que el paso 1 indique una receta concreta de plato y no una preparación intermedia. Añadir prueba unitaria: `TriggerCookingStarted` con `prep_cocer_ing_meat` no debe cambiar el paso.

#### C-03 — MENOR — El paso 0 avanza con compras "Paquete" antes de que el ingrediente llegue al inventario

- **Evidencia**:
  - `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:159-166`: en modalidad `Paquete`, el pedido se crea con `status = EnCamino` y `availableAtUtc = now + DeliverySeconds`.
  - `PhoneShopService.cs:169` solo agrega el ítem al inventario en modalidad `Directo`; sin embargo, `:189-190` notifica `GameEvents.TriggerPhoneShopPurchased(...)` en ambos modos. En el carrito ocurre lo mismo (`:305-306,338`).
  - `TutorialManager.HandlePhoneShopPurchased` (`TutorialManager.cs:122-126`) avanza de `HarvestFirstCrop` a `CookFirstDish` en cuanto se dispara el evento, sin verificar que el ingrediente ya esté en el inventario.
- **Reproducción**: en el paso 0 comprar por el teléfono con la modalidad "Paquete Buzón" (más barata). El tutorial cambia de inmediato a "Cocina el Plato", pero el/los ingredientes comprados figuran "En Camino" y no están disponibles hasta pasados 120 s; solo pueden cocinarse los ingredientes del paquete inicial.
- **Impacto**: fricción de onboarding; no bloquea porque el paquete inicial permite cocinar o porque el pedido llega en 2 minutos reales, pero contradice el propósito del paso 0 ("compra tus primeros ingredientes").
- **Propuesta de corrección**: avanzar el paso 0 solo con `DeliveryMode == Directo` o cuando se reclame/entregue el paquete (nuevo evento `OnPhonePackageDelivered`/verificación de inventario). Si se quiere permitir Paquete en el tutorial, mostrar un mensaje que indique esperar la entrega y no avanzar hasta que el ítem esté en inventario.

---

## D. SOSPECHA y elementos no verificados en ejecución

1. **SOSPECHA — Cancelación por modo construcción / timeout de `WalkTo`**: `KitchenActor.WalkTo` (referenciado en `KitchenActor.cs:491-521`) usa un timeout de 8 s por celda y falla si el modo construcción está activo. Estáticamente el `finally` de cada rutina llama `FinishTask()`, que libera reservas (`KitchenActor.cs:449-469`), por lo que no se identifica un bloqueo permanente; no se ejecutó Play Mode para confirmar el comportamiento real si el jugador entra en modo construcción en mitad de un servicio.
2. **SOSPECHA — `RestaurantBootstrap.RepairCanonicalSceneLayoutAtRuntime` contiene lógica de ciudad**: mueve `VendorBuilding` a un layout de mercado, `CropPlot` a `(8,17),(13,17),(18,17)` y `ExpansionSign` a `(-13,7.5)` (`RestaurantBootstrap.cs:1298-1361`), incompatible con R37 si se ejecutara en `02_Restaurant`. Sin embargo, la escena tiene `respectAuthoredWorldLayout: 1` y `RegisterExistingSceneObjects` solo la ejecuta si el flag es falso (`RestaurantBootstrap.cs:1364-1369`), por lo que no se activa en la escena actual. Riesgo latente si una escena/instancia lo cambia a 0.
3. **SOSPECHA — Generadores del editor**: `RestaurantSceneSetupEditor.SetupRestaurantScene` y `RepairRestaurantSceneStations` no fueron ejecutados (no se abrió Unity). La conformidad de la escena serializada se verificó por lectura del YAML; cualquier cambio futuro que se haga solo en el generador y no se guarde en escena no está cubierto aquí.
4. **SOSPECHA — Cadenas de conservación/descongelación y UI**: la deducción de que los productos congelados se descongelan y que el mostrador abre `PreservationUI` proviene de lectura estática (`ApplianceWorkstation.cs`, `PhoneShopService.cs`, `DeliveryCounter.cs`); no se ejecutó la UI real.

---

## E. Orden recomendado de corrección

1. **B-01 + C-01** (bloqueo de onboarding y flecha errónea): actualizar el guion/flecha del paso 2 para abrir el restaurante y luego apuntar a la mesa con pedido pendiente (no al mostrador). Con esto el tutorial deja de ser un callejón sin salida y el flujo de primer cliente cierra.
2. **C-02** (avance indebido del paso 1): filtrar `OnCookingStarted` para platos emplatados (`outputIngredient == null`).
3. **C-03** (Paquete en paso 0): no avanzar hasta la entrega real del pedido.
4. **A-01** (sprites direccionales faltantes en 3 estaciones iniciales + `crop_plot`) y **A-02** (IDs extra en `StarterFurnitureIDs`): higiene de contrato de assets/datos.

---

*Fin del informe. Sin ejecución de Unity ni modificación de archivos distintos a este documento.*
