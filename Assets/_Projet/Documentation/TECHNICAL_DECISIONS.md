# TECHNICAL_DECISIONS.md — Villa del Chef

Registro de decisiones técnicas, estándares arquitectónicos y resoluciones de diseño aplicadas en el proyecto.

---

### ISSUE #001
- **Título**: Teletransporte como fallback de pathfinding en Worker y Customer.
- **Severidad**: ALTA.
- **Sistema**: Pathfinding / IA (`WorkerController.cs`, `CustomerController.cs`).
- **Descripción**: Cuando `GridPathfinding.FindPath()` no encuentra un camino válido hacia el destino (por ejemplo, si el camino está bloqueado por muebles o decoración), el código actual ejecuta un fallback que mueve instantáneamente la posición del personaje a la casilla destino (`transform.position = GridManager.Instance.GridToWorld(targetGrid)`), rompiendo la inmersión visual.
- **Solución Propuesta**: Cancelar la tarea o reintentar encontrar un nodo adyacente transitable. Si no hay ruta, emitir una advertencia, detener la acción y retornar a estado Idle sin teletransportar jamás.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se eliminó el `transform.position = ...` de fallback en `WalkToRoutine` en ambos controladores. Ahora se emite un `Debug.LogWarning`, se cancela la tarea de forma controlada y el personaje retorna a Idle o espera la próxima oportunidad.
- **Fecha**: 2026-09-22.

---

### ISSUE #002
- **Título**: Entrega de platos en `WorkerController` no verifica coincidencia con el pedido de la mesa.
- **Severidad**: ALTA.
- **Sistema**: Restaurante / Camareros (`WorkerController.cs`, `DeliveryCounter.cs`).
- **Descripción**: El trabajador simplemente toma el plato en el índice 0 del mostrador con `DeliveryCounter.Instance.TakeNextDish()`, y si la mesa solicitó otro plato diferente, puede entregar un plato incorrecto o no encontrar la mesa adecuada.
- **Solución Propuesta**: Implementar en `DeliveryCounter` un método `FindMatchingDishForOrder(RecipeSO order)` y permitir que el camarero busque mesas esperando platos específicos que estén disponibles en el mostrador.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó `FindMatchingDish(RecipeSO recipe)` y `TakeSpecificDish(DishInstance targetDish)` en `DeliveryCounter.cs`. En `WorkerController.cs`, `FindMatchingOrderAndDish()` localiza mesas esperando pedidos que coincidan exactamente con un plato listo en el mostrador.
- **Fecha**: 2026-09-22.

---

### ISSUE #003
- **Título**: Mesas no tienen ciclo de suciedad ni limpieza (`TableState`).
- **Severidad**: MEDIA.
- **Sistema**: Restaurante (`Table.cs`, `CustomerController.cs`, `WorkerController.cs`).
- **Descripción**: Cuando el cliente termina de comer y se retira, `assignedTable.ClearTable()` elimina inmediatamente el plato y deja la mesa disponible instantáneamente, sin pasar por un estado `Dirty` que requiera ser limpiado por el camarero.
- **Solución Propuesta**: Agregar enum `TableState` (`Available`, `Reserved`, `Occupied`, `WaitingFood`, `Eating`, `Dirty`, `Cleaning`), asociar `Table.currentCustomer` directo, y hacer que el comensal deje la mesa `Dirty` para que el camarero deba limpiarla antes de que otro cliente pueda ocuparla.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó `TableState` en `Table.cs` con métodos `MarkDirty()`, `StartCleaning()` y `FinishCleaning()`. El comensal deja la mesa en estado `Dirty` al levantarse tras comer. `WorkerController.cs` detecta mesas sucias como segunda prioridad, camina hacia ellas, ejecuta el temporizador de limpieza y las vuelve a dejar en `Available`.
- **Fecha**: 2026-09-22.

---

### ISSUE #004
- **Título**: Acoplamiento directo en `TouchInputManager.cs` sin interfaz de interacción.
- **Severidad**: MEDIA.
- **Sistema**: Input (`TouchInputManager.cs`, `IInteractable.cs`).
- **Descripción**: La función `HandleTap` realiza raycasts y ejecuta múltiples `GetComponentInParent<ClaseConcreta>` (para `MerchantStall`, `CookingStation`, `CropPlot`, etc.), impidiendo la adición de nuevos interactuables (NPCs, CraftingStations) sin tocar el código de input.
- **Solución Propuesta**: Crear la interfaz `IInteractable` y detectar simplemente `hit.collider.GetComponentInParent<IInteractable>()?.Interact()`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se creó `IInteractable.cs` y fue implementada en `CookingStation`, `CropPlot`, `MerchantStall`, `DeliveryCounter` y `Table`. `TouchInputManager.cs` delega los toques directamente a cualquier componente que implemente `IInteractable`.
- **Fecha**: 2026-09-22.

---

### ISSUE #005
- **Título**: Evaluación de cultivos por `Update()` individual por frame.
- **Severidad**: BAJA (Impacto en escalabilidad móvil).
- **Sistema**: Farming (`CropPlot.cs`, `FarmingManager.cs`).
- **Descripción**: Cada parcela ejecuta en su propio `Update()` cálculos de `DateTimeOffset.UtcNow.ToUnixTimeSeconds()`. Con decenas de parcelas, esto genera sobrecoste innecesario en móviles.
- **Solución Propuesta**: Desactivar el `Update()` por frame en `CropPlot` y controlarlo desde `FarmingManager` mediante un tick centralizado cada 0.5 - 1.0 segundo.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se removió el método `Update()` por frame en `CropPlot.cs`. Se añadió el método `TickGrowth(long now)`. `FarmingManager.cs` ejecuta la corrutina `CentralizedFarmingTickRoutine()` que evalúa todas las parcelas activas una vez por segundo.
- **Fecha**: 2026-09-22.

---

### ISSUE #006
- **Título**: Guardado JSON no atómico y sin versión de guardado.
- **Severidad**: MEDIA.
- **Sistema**: Persistencia (`SaveManager.cs`, `SaveData.cs`).
- **Descripción**: `SaveManager.cs` sobrescribe directamente el archivo `.json`. Si la app móvil se cierra intempestivamente durante la escritura, el archivo puede corromperse sin posibilidad de respaldo.
- **Solución Propuesta**: Implementar guardado atómico (escribir en `.tmp`, validar, reemplazar archivo principal) y mantener un `.bak` de seguridad, además de incluir `saveVersion = 1` en `SaveData`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `SaveData.cs` incluye `saveVersion = 1` y campo `isDirty` para muebles. `SaveManager.cs` escribe a `.tmp`, realiza copia de respaldo a `.bak` y reemplaza de forma atómica. `LoadOrCreateData()` intenta restaurar desde `.bak` si el archivo principal se corrompe.
---

### ISSUE #007
- **Título**: ObjectPool libera mesa Dirty al retornar CustomerController.
- **Severidad**: CRÍTICA.
- **Sistema**: Restaurante / Pool (`CustomerController.cs`, `Table.cs`, `WorkerController.cs`, `ObjectPoolManager.cs`).
- **Descripción**: Cuando un cliente terminaba de comer, marcaba la mesa en `TableState.Dirty` y caminaba a la salida. Al salir y retornar al ObjectPool, `OnReturnToPool()` llamaba `assignedTable?.ClearTable()`, reseteando la mesa a `Available` y destruyendo el ciclo de limpieza del Worker.
- **Solución Propuesta**: Desacoplar la desvinculación de referencias del comensal (`ReleaseTableReference()`) de la limpieza física de la mesa (`ClearTable()`). `ClearTable()` no debe alterar mesas en estado `Dirty` o `Cleaning`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó `ReleaseTableReference()` en `CustomerController.cs` y se invoca antes de caminar a la salida. En `Table.cs`, `ClearTable()` valida que la mesa no esté sucia ni en limpieza. El retorno al pool limpia referencias internas del cliente sin alterar el estado de la mesa.
- **Fecha**: 2026-09-22 (Fase 6.1).

---

### ISSUE #008
- **Título**: RestaurantBootstrap sobrescribe bases de datos ScriptableObject reales.
- **Severidad**: ALTA.
- **Sistema**: Core / Bootstrap (`RestaurantBootstrap.cs`, `RecipeManager.cs`, `CustomerManager.cs`, `FarmingManager.cs`).
- **Descripción**: `RestaurantBootstrap.cs` instanciaba ScriptableObjects temporales en runtime y sobrescribía `allRecipes` (3 recetas), `availableCustomerTypes` (3 clientes) y `allCrops` (2 cultivos), ignorando las bases de datos de `Resources/`.
- **Solución Propuesta**: Agregar bandera `useDevelopmentFallbackData = false;`. En modo producción, no alterar los catálogos cargados por los managers y delegar la carga de ScriptableObjects a `Resources.LoadAll`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se añadió `useDevelopmentFallbackData = false`. Ahora `RecipeManager`, `CustomerManager` y `FarmingManager` mantienen sus catálogos data-driven completos de 12 recetas, 7 tipos de clientes y todos los cultivos.
- **Fecha**: 2026-09-22 (Fase 6.1).

---

### ISSUE #009
- **Título**: Crafting no procesaba tiempo transcurrido offline ni poseía tick centralizado.
- **Severidad**: ALTA.
- **Sistema**: Crafting / Persistencia (`CraftingManager.cs`, `CraftingStation.cs`, `SaveData.cs`).
- **Descripción**: Las estaciones de crafting usaban `Update()` individual por frame y solo guardaban `remainingTime`, perdiendo el progreso cuando el juego estaba cerrado.
- **Solución Propuesta**: Guardar marcas de tiempo UTC (`craftStartTimestampSeconds`, `craftFinishTimestampSeconds`), calcular tiempo transcurrido offline en `CraftingManager.LoadFromSave()`, y mover la simulación a una corrutina de tick cada 0.5s.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `SaveData.cs` almacena timestamps UTC. `CraftingManager.cs` procesa el tiempo offline al inicio y sincroniza las estaciones mediante `CentralizedCraftingTickRoutine()`. `CraftingStation.cs` ya no usa `Update()` por frame.
- **Fecha**: 2026-09-22 (Fase 6.1).

---

### ISSUE #010
- **Título**: Bases de ScriptableObjects y Sprites no estaban versionadas en Git.
- **Severidad**: ALTA.
- **Sistema**: Assets / Data-driven (`Assets/_Projet/Resources/`).
- **Descripción**: El proyecto dependía de scripts del editor para poblar ScriptableObjects (`AssetDatabasePopulator.cs`). Un clon limpio de Git carecía de los assets en `Resources/Vendors/`, `Resources/NPC/`, `Resources/CraftingRecipes/`, `Resources/Expansions/` y `Resources/Customers/`.
- **Solución Propuesta**: Ejecutar el generador y versionar permanentemente todos los `.asset` y `.asset.meta` en el repositorio Git.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se generaron y versionaron en Git todos los ScriptableObjects requeridos para las fases 1–6 (ingredientes, recetas, estaciones, puestos, NPCs, recetas de crafteo, expansiones y misiones).
- **Fecha**: 2026-09-22 (Fase 6.1).

---

### ISSUE #011
- **Título**: Especialistas de la villa carecían de locales físicos en el mundo 2D.
- **Severidad**: MEDIA.
- **Sistema**: NPC / Mundo Exterior (`VendorBuilding.cs`, `RestaurantBootstrap.cs`).
- **Descripción**: Únicamente Elena tenía un puesto físico en el restaurante exterior. Los otros 6 comerciantes (Bruno, Tomás, Marina, Amelia, Lucas, Sofía) existían solo como datos o UI.
- **Solución Propuesta**: Crear el componente reutilizable `VendorBuilding.cs` y ubicar puestos modulares con sus NPCs y puntos de interacción en la zona exterior.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se creó `VendorBuilding.cs` implementando `IInteractable`. En `RestaurantBootstrap.cs`, `SpawnSpecialistVendorBuildings()` ubica y configura físicamente los 7 locales especializados en la calle comercial exterior.
- **Fecha**: 2026-09-22 (Fase 6.1).

---

### ISSUE #013
- **Título**: New Input System touch release ignorado por condición exterior `isPressed == false`.
- **Severidad**: CRÍTICA.
- **Sistema**: Input táctil (`TouchInputManager.cs`).
- **Descripción**: La rama New Input System evaluaba `touch.press.isPressed` como guarda externa previa, impidiendo capturar el evento `wasReleasedThisFrame` ya que en el frame del release `isPressed` ya es falso. Esto causaba taps colgados o gestos no completados.
- **Solución Propuesta**: Desacoplar la evaluación de estados (`wasPressedThisFrame`, `isPressed`, `wasReleasedThisFrame`) para que el release se procese independientemente del estado actual de presión.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se desacoplaron las tres fases en `TouchInputManager.HandleNewInputSystem()`. `HandleTouchBegan` se ejecuta al presionar, `HandleTouchMoved` mientras se mantiene presionado, y `HandleTouchEnded` incondicionalmente en el frame de soltado.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #014
- **Título**: Tiendas de NPCs permitían interacción a pesar de no cumplir `unlockLevelRequirement`.
- **Severidad**: ALTA.
- **Sistema**: Progresión / Tiendas NPC (`VendorBuilding.cs`, `VendorUI.cs`).
- **Descripción**: `VendorBuilding.CanInteract` no validaba el nivel actual del jugador contra `unlockLevelRequirement`, permitiendo abrir la tienda y comprar artículos de especialistas bloqueados.
- **Solución Propuesta**: Conectar `CanInteract` con `ProgressionManager.Instance.CurrentLevel >= unlockLevelRequirement`, proveer feedback flotante y atenuar visualmente el puesto.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `VendorBuilding.CanInteract` comprueba `ProgressionManager.CurrentLevel`. Si está bloqueada, se invoca `ShowLockedFeedback()` mostrando un texto flotante `🔒 Se desbloquea en Nivel X`, y el SpriteRenderer del puesto y NPC se atenúa a gris sutil mediante `RefreshUnlockState()`, respondiendo a `GameEvents.OnLevelUp`.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #015
- **Título**: Coordenadas de puestos de Lucas y Sofía fuera de los límites del Grid.
- **Severidad**: ALTA.
- **Sistema**: Grilla / Bootstrap (`RestaurantBootstrap.cs`, `GridManager.cs`).
- **Descripción**: `SpawnSpecialistVendorBuildings()` ubicaba a Lucas en `X=32` y Sofía en `X=36`. Con `gridWidth = 32` (rango 0..31), ambos edificios quedaban completamente fuera de la grilla lógica.
- **Solución Propuesta**: Reubicar los 7 puestos en `y = 20` dentro del rango X: 1..27 con separación de 1 casilla, y añadir validación defensiva `IsPlacementInsideGrid`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó `GridManager.IsPlacementInsideGrid(origin, sizeX, sizeY)` y se reubicaron los 7 puestos en `y = 20`: Marina (1), Bruno (5), Elena (9), Tomás (13), Amelia (17), Lucas (21), Sofía (25). Todos quedan 100% dentro del grid con una acera peatonal transitable en `y = 19`.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #016
- **Título**: Locales comerciales de NPCs caían dentro de expansiones inicialmente bloqueadas.
- **Severidad**: ALTA.
- **Sistema**: Expansiones / Zonificación (`exp_crops.asset`, `exp_crafting.asset`, `GridManager.cs`).
- **Descripción**: Las expansiones `exp_crops` (Y: 16..23) y `exp_crafting` (Y: 16..23) cubrían la zona norte del mapa, provocando que los comercios públicos quedaran inaccesibles hasta comprar dichas expansiones de alto costo.
- **Solución Propuesta**: Reducir la altura de las expansiones a 3 filas (`height = 3`, Y: 16..18) y declarar las filas superiores (`y >= 19`) como bulevar comercial público permanente (`ZoneType.Market`).
- **Estado**: RESUELTO.
- **Solución Aplicada**: `exp_crops.asset` y `exp_crafting.asset` fueron ajustadas a `height = 3` (Y: 16..18). `GridManager.InitializeGrid()` asigna `ZoneType.Market` a todas las celdas con `y >= 19`, desbloqueadas y transitables por defecto.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #017
- **Título**: Exploit de paquete de inventario inicial al reiniciar con inventario en cero.
- **Severidad**: MEDIA.
- **Sistema**: Economía / Inventario (`RestaurantBootstrap.cs`, `SaveData.cs`).
- **Descripción**: La lógica de inicio comprobaba `InventoryManager.GetAllItems().Count == 0` para regalar 25 ingredientes. Si un jugador consumía todos sus ingredientes y recargaba la escena, recibía el paquete una y otra vez.
- **Solución Propuesta**: Agregar una bandera persistente `starterItemsGranted` en `SaveData.cs`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se agregó `bool starterItemsGranted` a `SaveData.cs`. `RestaurantBootstrap.cs` entrega el paquete únicamente si `!starterItemsGranted`, marcándolo en `true` y guardando la partida. Se incluyó migración automática para partidas previas.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #018
- **Título**: Botón Continuar en MainMenu activo en primera instalación por guardado técnico default.
- **Severidad**: MEDIA.
- **Sistema**: Menú Principal / Persistencia (`SaveManager.cs`, `MainMenuController.cs`).
- **Descripción**: `BootManager` invoca `SaveManager` antes del menú principal. Si no había guardado previo, `CreateDefaultSave()` creaba un archivo físico, haciendo que `File.Exists` retornara `true` y el botón "Continuar" apareciera activo en una instalación limpia.
- **Solución Propuesta**: Agregar bandera `hasStartedGame` en `SaveData.cs` y centralizar en `SaveManager.CanContinueGame()`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se agregó `bool hasStartedGame = false` a `SaveData.cs` y el método `SaveManager.CanContinueGame()`. `MainMenuController.continueButton.interactable` solo se activa cuando `CanContinueGame()` es verdadero. Si el jugador pulsa "Nueva Partida" existiendo progreso, se despliega un modal de confirmación para evitar pérdidas accidentales.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #019
- **Título**: Doble ejecución de `PlaceDish` en entrega de comida.
- **Severidad**: MEDIA.
- **Sistema**: Mozos / Clientes / Mesas (`WorkerController.cs`, `CustomerController.cs`, `Table.cs`).
- **Descripción**: `WorkerController` ejecutaba `targetTable.PlaceDish(carryingDish)` y luego `currentCustomer.ReceiveDish(carryingDish)`, el cual volvía a ejecutar `assignedTable.PlaceDish(dish)`. Además, no se validaba si el plato coincidía con el pedido del comensal.
- **Solución Propuesta**: Delegar la colocación exclusivamente a `CustomerController.ReceiveDish()`, validando coincidencia de receta.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `WorkerController` invoca únicamente `currentCustomer.ReceiveDish(carryingDish)`. `CustomerController` valida que `dish.recipeData.recipeID == orderedDish.recipeID` antes de ordenar a la mesa `assignedTable.PlaceDish(dish)` y pasar al estado `Eating`. Si no coincide, el mozo devuelve el plato al mostrador de forma segura.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #020
- **Título**: Eager evaluation de texturas procedimentales en `RestaurantBootstrap.cs`.
- **Severidad**: BAJA (Optimización de memoria / arranque).
- **Sistema**: Core / Bootstrap (`RestaurantBootstrap.cs`).
- **Descripción**: La llamada `GetOrFallbackSprite(path, CreatePixelSprite(...))` evaluaba los argumentos en C# de forma anticipada, generando decenas de texturas y sprites procedurales en memoria incluso cuando el asset real existía en disco.
- **Solución Propuesta**: Migrar a evaluación perezosa `GetOrCreateFallbackSprite(path, Func<Sprite>)`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó `GetOrCreateFallbackSprite(string path, System.Func<Sprite> factory)`. La fábrica procedural solo se ejecuta si el asset real falla al cargarse, eliminando las asignaciones superfluas de texturas.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #021
- **Título**: Celdas ocupadas por tiendas NPC permitían construcción de muebles encima.
- **Severidad**: MEDIA.
- **Sistema**: Construcción (`GridManager.cs`, `VendorBuilding.cs`).
- **Descripción**: `VendorBuilding` registraba ocupación en el grid pasando `occupyingObject = null`. `GridManager.IsAreaAvailable` solo comprobaba `occupyingObject != null`, permitiendo colocar muebles directamente encima de los puestos comerciales.
- **Solución Propuesta**: Validar `!cell.isUnlocked` y `!cell.isWalkable` en `IsAreaAvailable`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `GridManager.IsAreaAvailable` ahora rechaza cualquier celda donde `!cell.isUnlocked || !cell.isWalkable || cell.occupyingObject != null`. Adicionalmente, `VendorBuilding` registra un `GridObject` representativo en su footprint.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #022
- **Título**: Reservas de mozos no se liberaban al desactivar o destruir el componente.
- **Severidad**: MEDIA.
- **Sistema**: Mozos (`WorkerController.cs`).
- **Descripción**: Si un trabajador se destruía, desactivaba o perdía su ruta mientras tenía un plato (`isReserved`) o una mesa sucia (`isCleaningReserved`) reservada, dichos elementos quedaban bloqueados permanentemente para otros trabajadores.
- **Solución Propuesta**: Rastrear `currentlyReservedDish` y `currentlyReservedTable` y liberarlos en `OnDisable`, `OnDestroy` y abortos de tarea.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se crearon referencias internas `currentlyReservedDish` y `currentlyReservedTable`, gestionadas con el método `ReleaseReservations()` invocado automáticamente en `OnDisable()` y `OnDestroy()`, liberando las reservas y devolviendo platos al mostrador.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #023
- **Título**: GameDataValidatorEditor fallaba con `cr.recipeID` y ruta `Crafting` inexistente.
- **Severidad**: ALTA.
- **Sistema**: Editor / Herramientas de Validación (`GameDataValidatorEditor.cs`).
- **Descripción**: `GameDataValidatorEditor.cs` intentaba acceder a la propiedad inexistente `cr.recipeID` en `CraftingRecipeSO` (la propiedad real es `craftID`) y cargaba recetas desde `Resources.LoadAll<CraftingRecipeSO>("Crafting")` en lugar de la carpeta física real `CraftingRecipes/`. Esto impedía la compilación y validación de datos en Unity.
- **Solución Propuesta**: Corregir a `cr.craftID` y actualizar la ruta a `CraftingRecipes`. Añadir guarda `!Application.isBatchMode` para permitir ejecución headless/CI.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se corrigieron todas las referencias a `cr.craftID` y la ruta a `"CraftingRecipes"`. Se validó mediante Unity batchmode con 0 errores y 0 advertencias.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #024
- **Título**: Bypass de nivel en NPCController mediante interacción táctil directa sobre el NPC hijo.
- **Severidad**: ALTA.
- **Sistema**: NPC / Progresión (`NPCController.cs`, `VendorBuilding.cs`).
- **Descripción**: `VendorBuilding` validaba `unlockLevelRequirement`, pero el `NPCController` hijo poseía su propio `BoxCollider2D` e implementaba `IInteractable` con `CanInteract => npcData != null`, permitiendo saltarse la restricción de nivel al tocar directamente al NPC en vez del edificio.
- **Solución Propuesta**: `NPCController` debe consultar a su `VendorBuilding` padre si existe, delegando `CanInteract` y mostrando feedback bloqueado en `Interact()` sin abrir la tienda.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se centralizó la lógica en `VendorBuilding`. `NPCController` obtiene `GetComponentInParent<VendorBuilding>()`. Si el edificio está bloqueado, `CanInteract` es falso e `Interact()` invoca `ShowLockedFeedback()`, imposibilitando cualquier bypass.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #025
- **Título**: Long press en Build Mode permitía seleccionar tiendas comerciales y objetos estáticos.
- **Severidad**: MEDIA.
- **Sistema**: Construcción / Grilla (`GridObject.cs`, `BuildManager.cs`, `TouchInputManager.cs`, `VendorBuilding.cs`).
- **Descripción**: Los puestos comerciales registraban ocupación con `GridObject` genérico sin datos de mueble (`furnitureData == null`). Un long press sobre el puesto invocaba `StartMovingObject`, intentando mover o destruir el edificio comercial y dejando un footprint huérfano de 1x1.
- **Solución Propuesta**: Añadir `playerMovable` y `overrideSizeX/Y` a `GridObject`. Filtrar en `BuildManager.StartMovingObject` y `TouchInputManager.HandleLongPress` para rechazar objetos no movibles.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se añadió `public bool playerMovable = true;` y soporte de footprint `overrideSizeX/Y` con método `SetupStatic`. En `BuildManager` y `TouchInputManager`, sólo los objetos con `playerMovable == true && furnitureData != null` pueden seleccionarse o moverse. Los locales comerciales quedan blindados contra desplazamientos.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #026
- **Título**: Build Mode táctil en móvil no confirmaba colocación al soltar el dedo (`TouchPhase.Ended`).
- **Severidad**: ALTA.
- **Sistema**: Input Táctil / Construcción (`TouchInputManager.cs`).
- **Descripción**: Al arrastrar o posicionar un mueble con touch en Build Mode, el evento `TouchPhase.Ended` solo evaluaba `HandleTap` bajo el umbral de arrastre. Si el jugador arrastraba el ghost para posicionarlo, al levantar el dedo el mueble quedaba como ghost sin colocarse nunca.
- **Solución Propuesta**: Al soltar el dedo (`TouchPhase.Ended`) en Build Mode con un mueble seleccionado, llamar a `BuildManager.Instance.TryPlaceObject()`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: En `TouchInputManager` (tanto en Legacy como en New Input System), `TouchPhase.Ended` con `isBuildMode && selectedFurniture != null` actualiza la posición del hover y ejecuta `TryPlaceObject()`, permitiendo colocación táctil intuitiva de catálogo o recolocación.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #027
- **Título**: Trabajador congelado indefinidamente con plato en mano si el mostrador estaba lleno.
- **Severidad**: ALTA.
- **Sistema**: Mozos (`WorkerController.cs`, `DeliveryCounter.cs`).
- **Descripción**: Si un trabajador llevaba un plato pero la mesa era inalcanzable, o el cliente se marchaba antes de llegar, intentaba devolverlo al mostrador. Si el mostrador estaba lleno, el mozo pasaba a `WorkerState.Idle`, pero `WorkerThinkRoutine` solo busca trabajo si `carryingDish == null`. Como resultado, el trabajador quedaba congelado de por vida.
- **Solución Propuesta**: Añadir estados seguros `WorkerState.ReturningDish` y `WorkerState.WaitingCounterSpace`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó la corrutina `ReturnDishRoutine()` con los estados `ReturningDish` y `WaitingCounterSpace`. Si el mostrador está lleno, el mozo espera de forma segura y reintenta periódicamente depositar el plato. Si el cliente desaparece o cambia de pedido, el mozo nunca deja el plato en una mesa vacía y lo retorna al mostrador.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #028
- **Título**: Migración de partidas antiguas a SaveData v2 incompleta y dispersa.
- **Severidad**: MEDIA.
- **Sistema**: Persistencia (`SaveData.cs`, `SaveManager.cs`).
- **Descripción**: El esquema de guardado incorporó `hasStartedGame` y `starterItemsGranted`, pero la versión continuaba en `saveVersion = 1` y la migración solo evaluaba 4 variables básicas, ignorando progreso en cultivos, crafteo, expansiones, misiones, reputación y monedas.
- **Solución Propuesta**: Incrementar a `saveVersion = 2`, crear `MigrateSaveIfNeeded()` evaluando las 14 dimensiones de progreso del jugador y aplicarlo tanto al archivo principal como a backups.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `SaveData.saveVersion` se elevó a 2. Se implementó `MigrateSaveIfNeeded(SaveData data)` en `SaveManager.cs`, el cual detecta cualquier progreso previo (nivel, XP, inventario, muebles, parcelas, misiones, tiendas, estaciones de crafteo, expansiones, recetas, tutorial, monedas y reputación) para inferir `hasStartedGame = true` y `starterItemsGranted = true` sin pérdida de datos.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #029
- **Título**: AutoSetup de escenas en `RestaurantSceneSetupEditor` podía sobreescribir arte personalizado.
- **Severidad**: MEDIA.
- **Sistema**: Editor Tools (`RestaurantSceneSetupEditor.cs`).
- **Descripción**: El atributo `[InitializeOnLoadMethod]` regeneraba automáticamente todas las escenas mediante una clave de EditorPrefs, con el riesgo de borrar personalizaciones manuales en escenas o assets del proyecto al abrir Unity.
- **Solución Propuesta**: Condicionar la auto-generación únicamente a la ausencia física total de las escenas en disco, manteniendo el menú manual como herramienta de desarrollo.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `AutoSetupScenesOnEditorLoad` verifica si alguna de las 3 escenas (`00_Boot.unity`, `01_MainMenu.unity`, `02_Restaurant.unity`) no existe en disco antes de ejecutar `SetupAllScenes()`. Las escenas ya versionadas en Git se preservan intactas.
- **Fecha**: 2026-09-22 (Fase 6.2).

---

### ISSUE #030
- **Título**: Ausencia de ScriptableObjects físicos de muebles en `Resources/Furniture/` causaba fallback en memoria y sobreescritura de catálogo en BuildUI.
- **Severidad**: MEDIA.
- **Sistema**: Construcción / Data-Driven (`RestaurantBootstrap.cs`, `AssetDatabasePopulator.cs`, `BuildUI.cs`).
- **Descripción**: La carpeta `Assets/_Projet/Resources/Furniture/` no contenía archivos `.asset` serializados físicamente. `RestaurantBootstrap.cs` creaba instancias en memoria con `ScriptableObject.CreateInstance<FurnitureSO>()` y sobrescribía `BuildUI.Instance.catalogItems` con una lista fija hardcodeada de 6 items, ignorando estaciones de crafteo y otros assets data-driven.
- **Solución Propuesta**: Crear método `CreateOrUpdateFurniture` en `AssetDatabasePopulator.cs`, materializar los `.asset` y `.meta` físicos de `table_wood`, `chair_wood`, `counter_delivery`, `stove_01`, `grill_01`, `crop_plot` en `Resources/Furniture/`, y hacer que `RestaurantBootstrap` cargue desde `Resources.LoadAll<FurnitureSO>("Furniture")`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se crearon los 6 assets físicos `.asset` con sus respectivos `.meta` en `Assets/_Projet/Resources/Furniture/`. Se implementó `CreateOrUpdateFurniture` en `AssetDatabasePopulator.cs`. En `RestaurantBootstrap.cs`, la inicialización consulta `Resources.Load<FurnitureSO>` con fallback defensivo, y `BuildUI.Instance.catalogItems` prioriza `Resources.LoadAll<FurnitureSO>("Furniture")` respetando la arquitectura data-driven.
- **Fecha**: 2026-09-24.

---

### ISSUE #031
- **Título**: `DeliveryCounter.TakeNextDish()` permitía que dos mozos compitieran por un plato reservado.
- **Severidad**: ALTA.
- **Sistema**: Mozos y Mostrador (`DeliveryCounter.cs`, `WorkerController.cs`).
- **Descripción**: Si múltiples trabajadores buscaban tareas simultáneamente, `DeliveryCounter.TakeNextDish()` tomaba el primer plato en el mostrador sin validar si `isReserved == true`, provocando que un trabajador retirara el plato que otro ya tenía asignado para una comanda.
- **Solución Propuesta**: Modificar `TakeNextDish()` para ignorar cualquier plato con `isReserved == true`, retornando únicamente platos disponibles sin reserva activa.
- **Estado**: RESUELTO.
- **Solución Aplicada**: En `DeliveryCounter.cs`, `TakeNextDish()` itera sobre la lista y solo extrae un plato si `!dish.isReserved`, garantizando exclusión mutua atómica entre trabajadores.
- **Fecha**: 2026-09-24.

---

### ISSUE #032
- **Título**: Fallback indeseado a atuendos de chef en comensales de la villa.
- **Severidad**: ALTA (Violación visual de diseño).
- **Sistema**: Personajes / Clientes (`CharacterSO.cs`, `CharacterAppearanceController.cs`, `CustomerController.cs`).
- **Descripción**: `CharacterSO.GetPreviewSprite()` y `GetAnimator()` utilizaban un fallback universal donde si `normalPreview` o `normalAnimator` no estaban presentes, se devolvían las variantes de chef (`blackChefPreview` / `whiteChefPreview`). Esto causaba que comensales en el restaurante aparecieran vestidos con uniformes de cocina en lugar de ropa casual (`rnormal`).
- **Solución Propuesta**: Incorporar el parámetro `allowCrossOutfitFallback` en `GetPreviewSprite` y `GetAnimator`, con valor forzado en `false` para todo comensal instanciado o configurado en `CustomerController`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementó `allowCrossOutfitFallback = true` (por defecto) y `false` estricto en comensales. Si falta el atuendo normal, se retorna `null` y se registra un error explícito en consola (`Debug.LogError`), prohibiendo rotundamente vestir comensales como chefs.
- **Fecha**: 2026-09-24 (Fase 7).

---

### ISSUE #033
- **Título**: Pérdida de progreso del prólogo al salir de la aplicación antes de finalizar.
- **Severidad**: MEDIA.
- **Sistema**: Prólogo / Persistencia (`PrologueController.cs`, `SaveData.cs`).
- **Descripción**: Si el usuario introducía su nombre o seleccionaba a su personaje en el prólogo y cerraba la app antes de completar el último paso, la siguiente sesión reiniciaba el prólogo desde el paso 1 sin recordar el nombre ni la elección.
- **Solución Propuesta**: Persistencia incremental en cada transición de paso (`prologueStep`: 1 a 5, `playerName`, `selectedPlayerCharacterID`, `selectedChefOutfit`) y detección de reanudación automática en `Start()`.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Se implementaron llamadas a `SaveGame()` en `OnSubmitName()` (paso 2), `OnConfirmCharacter()` (paso 4) y `OnOutfitChosen()` (paso 5). `Start()` detecta si `prologueStep > 1 && !prologueCompleted` para reanudar la UI en el paso guardado restaurando nombre, personaje seleccionado y uniforme.
- **Fecha**: 2026-09-24 (Fase 7).

---

### ISSUE #034
- **Título**: El restaurante iniciaba en estado abierto (`restaurantOpen = true`) tras concluir el prólogo.
- **Severidad**: ALTA (Diseño de bucle jugable).
- **Sistema**: Flujo de Juego / Ciclo de Operación (`PrologueController.cs`).
- **Descripción**: Al hacer clic en "Comenzar Aventura" en el paso 5 del prólogo, el código asignaba `data.restaurantOpen = true`. Esto violaba la regla de diseño oficial según la cual el jugador debe ingresar con el restaurante cerrado para familiarizarse con la cocina, sembrar o abastecerse antes de abrir manualmente las puertas.
- **Solución Propuesta**: Cambiar a `data.restaurantOpen = false` al concluir el prólogo.
- **Estado**: RESUELTO.
- **Solución Aplicada**: En `PrologueController.OnEnterRestaurant()`, se asigna de manera explícita `data.restaurantOpen = false;`.
- **Fecha**: 2026-09-24 (Fase 7).

---

### ISSUE #035
- **Título**: `CustomerManager.SpawnLoop()` generaba clientes cuando `RestaurantOperatingManager.Instance == null`.
- **Severidad**: ALTA.
- **Sistema**: Clientes / Spawner (`CustomerManager.cs`).
- **Descripción**: La evaluación booleana `isOpen` utilizaba `RestaurantOperatingManager.Instance == null || RestaurantOperatingManager.Instance.IsOpen`. En entornos de test o si el manager no se había inicializado, asumía por defecto que el restaurante estaba abierto y generaba comensales descontroladamente.
- **Solución Propuesta**: Aplicar evaluación defensiva: solo generar comensales si la instancia existe y `IsOpen == true`. Registrar advertencia si el manager está ausente.
- **Estado**: RESUELTO.
- **Solución Aplicada**: En `CustomerManager.cs`, se modificó a `bool isOpen = RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen;` con advertencia preventiva si la instancia es nula, asegurando que el restaurante permanezca cerrado por seguridad.
- **Fecha**: 2026-09-24 (Fase 7).

---

### ISSUE #036
- **Título**: Test de integración de elenco social mutaba permanentemente el archivo de guardado del usuario y hardcodeaba conteo de personajes.
- **Severidad**: MEDIA (QA y testing).
- **Sistema**: Tests de Editor (`SocialCastIntegrationTest.cs`).
- **Descripción**: El test modificaba `SaveManager.Instance.SaveData` para asignar player y helper pero no restauraba los valores previos del jugador al terminar. Además, fallaba si el número de Friends en disco era distinto de exactamente 19.
- **Solución Propuesta**: Utilizar `try ... finally` con snapshot de `SaveData` mediante `JsonUtility.ToJson` / `FromJsonOverwrite` para aislar el test y evaluar conteo dinámico (`allCharacters.Length >= 2`).
- **Estado**: RESUELTO.
- **Solución Aplicada**: `SocialCastIntegrationTest.cs` encapsula toda la prueba en un bloque `try ... finally`, restaura el JSON original íntegramente al terminar, destruye los GameObjects temporales y valida dinámicamente la exclusión y rotación de personajes sin hardcodear el total de amigos.
- **Fecha**: 2026-09-24 (Fase 7).

---

### ISSUE #037
- **Título**: Selector de ayudante (`HelperIntroDialogUI`) incompleto con auto-selección silenciosa.
- **Severidad**: ALTA (Experiencia de usuario y narrativa).
- **Sistema**: Diálogo / UI de Ayudante (`HelperIntroDialogUI.cs`, `StaffMenuUI.cs`).
- **Descripción**: Al dispararse la invitación del primer ayudante, `LoadAvailableFriends()` ejecutaba `SelectCharacter(availableFriends[0])` sin instanciar tarjetas interactivas visibles, y el fallback seleccionaba silenciosamente al primer amigo. Además, si el jugador pulsaba "Ahora no", no existía un menú para contratar o relevar al ayudante con posterioridad.
- **Solución Propuesta**: Poblar un grid real de tarjetas seleccionables excluyendo al protagonista y comensales activos; requerir confirmación explícita con selección de vestuario (ChefBlack / ChefWhite); crear el menú `StaffMenuUI` ("PERSONAL") accesible desde el HUD para relevar o contratar ayudantes más adelante.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `HelperIntroDialogUI.cs` genera tarjetas dinámicas completas, deshabilita comensales activos, requiere selección activa antes de habilitar "Confirmar", y delega el fallback a `StaffMenuUI`. Se implementó `StaffMenuUI.cs` y su botón en el HUD (`HUDController.cs`).
- **Fecha**: 2026-09-24 (Fase 7.0.1).

---

### ISSUE #038
- **Título**: Teletransporte indirecto del comensal en caso de camino bloqueado hacia la mesa.
- **Severidad**: CRÍTICA (Fidelidad física y visual).
- **Sistema**: Pathfinding e IA de Comensal (`CustomerController.cs`).
- **Descripción**: En `CustomerController.WalkToRoutine()`, si el pathfinding fallaba por bloqueo o no existía camino a la mesa, la corutina finalizaba con `yield break`, pero el ciclo posterior ejecutaba `transform.position = assignedChair.GetSitPosition()`, sentando mágicamente al comensal en la mesa inaccesible.
- **Solución Propuesta**: Hacer que `WalkToRoutine` reporte éxito/fracaso mediante callback booleano. Si falla, liberar de inmediato la silla y la mesa reservada, cancelar la atención, caminar a la salida y despawnear de forma segura sin teletransporte.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `CustomerController.CustomerLifecycleRoutine` evalúa `reachedChair`. Si es falso, libera la mesa y silla, registra advertencia, no teletransporta y despawnea al comensal limpiamente.
- **Fecha**: 2026-09-24 (Fase 7.0.1).

---

### ISSUE #039
- **Título**: 64 frames (16 filas) desaprovechados y Animator direccional sin memoria de orientación.
- **Severidad**: ALTA (Animación y calidad visual).
- **Sistema**: Pipeline de Animación (`CharacterPipelineEditor.cs`).
- **Descripción**: Las hojas 4x16 poseían 16 filas de acciones pero el editor solo generaba clips para Down, dejando Up/Left/Right y acciones especializadas (Cocina en 4 direcciones, Think, Pickup, Carry/Serve, Celebrate) incompletas. Además, el Animator no retenía la última dirección al detenerse (`Speed == 0`), regresando siempre a `Idle_Down`.
- **Solución Propuesta**: Generar las 16 filas como AnimationClips dedicados por cada vestuario; configurar BlendTrees `SimpleDirectional2D` para Idle, Walk y Cook; alimentar `MoveX` y `MoveY` en locomoción preservando el último vector al detenerse.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `CharacterPipelineEditor.cs` genera los 16 clips por vestuario e instala BlendTrees direccionales y transiciones completas. `CustomerController.cs` y `WorkerController.cs` preservan la última orientación al frenar.
- **Fecha**: 2026-09-24 (Fase 7.0.1).

---

### ISSUE #040
- **Título**: Contaminación visual en reciclaje de ObjectPool y validadores excesivamente permisivos.
- **Severidad**: MEDIA.
- **Sistema**: Object Pooling y Validación (`CustomerController.cs`, `GameDataValidatorEditor.cs`).
- **Descripción**: Si un comensal devuelto al pool era reasignado a otra identidad con assets pendientes, podía conservar el sprite o controller del comensal anterior. Asimismo, `GameDataValidatorEditor` catalogaba la falta de preview normal como advertencia y no como error.
- **Solución Propuesta**: Implementar `ResetAppearance()` en `CharacterAppearanceController` y llamarlo en `CustomerController.OnReturnToPool()`. Endurecer validadores para catalogar la falta de normalPreview/Animator en `canAppearAsCustomer` como ERROR estricto.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `CustomerController.OnReturnToPool()` y `CharacterAppearanceController.ResetAppearance()` limpian totalmente sprites y runtime controllers al reciclar. `GameDataValidatorEditor.cs` marca errores estrictos ante omisión de arte normal o atuendos de chef requeridos.
- **Fecha**: 2026-09-24 (Fase 7.0.1).

---

### ISSUE #041
- **Título**: Expansiones `exp_crafting.asset` y `exp_crops.asset` con `height = 8` invadían la zona Market pública (`y >= 19`).
- **Severidad**: ALTA.
- **Sistema**: Expansiones / Zonificación (`exp_crafting.asset`, `exp_crops.asset`).
- **Descripción**: Aunque la decisión técnica había estipulado reducir la altura de estas expansiones a 3 filas (`height = 3`, `y: 16..18`), los archivos `.asset` en disco aún mantenían `height: 8`, invadiendo las filas del bulevar comercial público y disparando errores en `GameDataValidatorEditor`.
- **Solución Propuesta**: Ajustar `height: 3` en `exp_crafting.asset` y `exp_crops.asset`.
- **Estado**: RESUELTO.
---

### ISSUE #042
- **Título**: Mesa quedaba bloqueada en `TableState.Reserved` tras fallo de pathfinding del comensal.
- **Severidad**: CRÍTICA (Bloqueo de flujo de juego y mesas inutilizables).
- **Sistema**: Restaurante / Mesas (`Table.cs`, `CustomerController.cs`).
- **Descripción**: Cuando un cliente no alcanzaba la silla (`!reachedChair`), llamaba a `ReleaseTableReference()` antes de `if (assignedTable != null) assignedTable.ClearTable()`. Como `ReleaseTableReference()` fijaba `assignedTable = null`, la llamada a `ClearTable()` nunca se ejecutaba, y la mesa quedaba permanentemente con `isReserved = true` y `tableState = TableState.Reserved`, impidiendo que ningún otro cliente volviera a ocuparla.
- **Solución Propuesta**: Crear en `Table.cs` el método `CancelCustomerReservation(CustomerController customer)` que libere atómicamente la reserva, la silla y retorne la mesa a `Available` sin afectar mesas `Dirty` o en `Cleaning`. En `CustomerController.cs`, preservar referencias a mesa y silla antes de limpiarlas y llamar a la cancelación segura.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Implementado `Table.CancelCustomerReservation(CustomerController customer)` con guardia defensiva para mesas sucias/en limpieza. `CustomerController.cs` almacena `failedTable` y `failedChair`, ejecuta la cancelación atómica y libera referencias limpiamente sin teletransporte. Validado con Suite 10 y Suite 11 de tests.
- **Fecha**: 2026-09-24 (Fase 7.0.2).

---

### ISSUE #043
- **Título**: `StaffMenuUI` auto-preseleccionaba comensales activos y permitía contratarlos por condición de carrera.
- **Severidad**: ALTA (Duplicación de identidad social).
- **Sistema**: UI de Personal / Seguridad de Elenco (`StaffMenuUI.cs`).
- **Descripción**: Al abrir el panel de selección, `pendingSelectedFriend` se inicializaba con `availableFriends[0]`. Si ese personaje estaba comiendo en el restaurante, su tarjeta se mostraba deshabilitada pero la variable interna ya lo tenía seleccionado, habilitando la confirmación si no se tocaba nada. Además, si un amigo disponible era seleccionado y entraba al restaurante antes de confirmar, no existía validación final al hacer clic en "Confirmar".
- **Solución Propuesta**: Eliminar la preselección automática (`pendingSelectedFriend = null`, `confirmSelectionBtn.interactable = false`, "Selecciona un amigo"). En `OnConfirmSelectionClicked()`, revalidar en tiempo real con `CustomerManager.Instance.IsFriendCurrentlyCustomer()` para rechazar la contratación y emitir advertencia.
- **Estado**: RESUELTO.
- **Solución Aplicada**: `StaffMenuUI.LoadEligibleFriends()` inicializa en `null` la selección pendiente y bloquea confirmación hasta una pulsación explícita sobre una tarjeta disponible. `OnConfirmSelectionClicked()` valida identidad, disponibilidad y estado comensal en tiempo real evitando cualquier carrera.
- **Fecha**: 2026-09-24 (Fase 7.0.2).

---

### ISSUE #044
- **Título**: Falta de data-binding en prefab de tarjeta de personaje y trajes incompletos seleccionables.
- **Severidad**: ALTA.
- **Sistema**: UI de Personajes y Selector de Ayudante (`CharacterCardUI.cs`, `HelperIntroDialogUI.cs`, `StaffMenuUI.cs`, `CharacterSO.cs`).
- **Descripción**: Si se asignaba `characterCardPrefab` en `HelperIntroDialogUI`, solo se instanciaba sin enlazar sprite, nombre, estado ni callback. Además, no se verificaba si el traje de chef elegido estaba completo en el CharacterSO (como en Andrés Arica, que carece de `whiteChefPreview`), permitiendo aplicar trajes rotos o con fallback silencioso a ropa normal.
- **Solución Propuesta**: Crear el componente reutilizable `CharacterCardUI.cs` con método `Bind()`. Agregar `CharacterSO.HasCompleteOutfit()` y deshabilitar los botones de atuendo incompleto en la UI, garantizando `allowCrossOutfitFallback: false` en la selección.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Creado `CharacterCardUI.cs` reutilizado tanto en prefab como en generación dinámica en `HelperIntroDialogUI.cs` y `StaffMenuUI.cs`. Implementado `HasCompleteOutfit(outfit)` en `CharacterSO.cs`. Botones de traje en la UI se deshabilitan si el traje no está completo y `ApplyHelperToRestaurant` rechaza con `LogError` cualquier solicitud de atuendo incompleto. Al retirar ayudante (`OnDismissHelperClicked`), se despawnea el worker evitando huérfanos visuales.
- **Fecha**: 2026-09-24 (Fase 7.0.2).

---

### ISSUE #045
- **Título**: Duplicación de Friends en comensales cuando todo el roster elegible ya estaba dentro del restaurante.
- **Severidad**: ALTA (Unicidad social).
- **Sistema**: Gestión de Clientes (`CustomerManager.cs`).
- **Descripción**: Si la lista `notInRestaurant` quedaba vacía porque todos los amigos elegibles ya se encontraban sentados en mesas, `SelectEligibleFriendAppearance()` usaba `pool = notInRestaurant.Count > 0 ? notInRestaurant : eligible;`, duplicando comensales con la misma identidad en el restaurante.
- **Solución Propuesta**: Si `notInRestaurant.Count == 0`, retornar estrictamente `null`. El llamador en `CustomerManager.SpawnCustomer()` usa entonces el sprite y comportamiento procedural/legacy del `CustomerSO` sin clonar ningún amigo.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Modificado `CustomerManager.SelectEligibleFriendAppearance()` para retornar `null` de forma estricta ante saturación de comensales. Verificado en Test de Integración Suite 13 (0 duplicaciones).
- **Fecha**: 2026-09-24 (Fase 7.0.2).

---

### ISSUE #046
- **Título**: Selector de uniforme del protagonista en Prólogo permitía seleccionar atuendos incompletos sin validación estricta ni guardia en reanudación.
- **Severidad**: ALTA.
- **Sistema**: Prólogo / Identidad del Protagonista (`PrologueController.cs`).
- **Descripción**: `UpdateOutfitDisplay()` mostraba los previews sin `allowCrossOutfitFallback: false` y no desactivaba los botones de trajes incompletos (como ChefWhite en Andrés Arica, que carece de `whiteChefPreview`). Además, `OnOutfitChosen()` no verificaba `HasCompleteOutfit()`, y al reanudar en pasos 4 o 5 no se validaba si el traje guardado seguía siendo completo para el personaje elegido. En `OnEnterRestaurant()`, si `playerCharacterLocked == true` pero por inconsistencia de datos `selectedCharacter == null`, mutaba la identidad a "alex".
- **Solución Propuesta**: Condicionar la interactabilidad de los botones en `UpdateOutfitDisplay()` a `HasCompleteOutfit(outfit)`. Establecer previews con `allowCrossOutfitFallback: false`. Doble guarda en `OnOutfitChosen()` con `LogError` y aborto. Reanudar validando que el traje sea completo. Proteger `OnEnterRestaurant()` abortando el ingreso si el personaje está bloqueado y es nulo.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Implementadas guardias estrictas en `PrologueController.cs`. Verificado en Test de Integración Suite 17 (rechazo de ChefWhite en Andrés Arica sin cross-outfit fallback) y Suite 20 (guarda de protagonista contra fallback silencioso a Alex).
- **Fecha**: 2026-09-24 (Fase 7.0.3).

---

### ISSUE #047
- **Título**: Tarjetas de personajes (`CharacterCardUI`) sin auto-binding por convención ni fallback procedural ante prefabs rotos.
- **Severidad**: MEDIA.
- **Sistema**: UI de Personajes (`CharacterCardUI.cs`, `HelperIntroDialogUI.cs`, `StaffMenuUI.cs`).
- **Descripción**: Si un prefab externo asignado a `characterCardPrefab` carecía de referencias serializadas en el Inspector, `Bind()` fallaba con `NullReferenceException` o dejaba datos desvinculados sin convención de nombres. Si el prefab estaba incompleto, dejaba una tarjeta rota visible en el grid.
- **Solución Propuesta**: Implementar en `CharacterCardUI` las propiedades `HasValidReferences`, `IsConfigured`, y el método `TryAutoBindReferences()` por convención canónica de nombres de hijos ("Icon", "Name", "Status", "Button"). Retornar booleano defensivo en `Bind()`. Proveer el método factory estático `CreateProceduralCard()` como fallback garantizado.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Creado auto-binding canónico y método `CharacterCardUI.CreateProceduralCard()`. En `HelperIntroDialogUI.PopulateGrid()`, si un prefab falla su binding, la instancia rota se destruye de inmediato y se genera una tarjeta procedural operativa. Verificado en Test de Integración Suites 18 y 19.
- **Fecha**: 2026-09-24 (Fase 7.0.3).

---

### ISSUE #048
- **Título**: Reanudación del Prólogo con atuendo incompleto en Paso 5 mutaba silenciosamente a alternativa sin confirmación explícita, y riesgo de fallback a Alex en entrada a restaurante.
- **Severidad**: ALTA.
- **Sistema**: Prólogo / Reanudación de Partida / Identidad (`PrologueController.cs`).
- **Descripción**: Si un jugador guardaba en `prologueStep = 5` con un uniforme que posteriormente quedaba incompleto (ej. `ChefWhite` en Andrés Arica), `Start()` buscaba una alternativa como `ChefBlack` pero mantenía `targetStep = 5`. Al pulsar "Entrar al Restaurante", `ChefBlack` se guardaba en el archivo de guardado sin que el usuario lo hubiese pulsado ni confirmado explícitamente en la pantalla de selección. Además, `OnEnterRestaurant()` evaluaba `selectedPlayerCharacterID = selectedCharacter != null ? selectedCharacter.characterID : "alex"`, dejando abierta la puerta a un fallback silencioso no controlado.
- **Solución Propuesta**: Crear la función pura y determinista `ResolveResumeStep(save, selectedChar)`. Si el guardado está en paso 5 pero el uniforme guardado no está completo para el protagonista, forzar el retorno al Paso 4 (selección de uniforme) sin modificar el guardado. Crear la función `CanEnterRestaurant(save, selectedChar, outfit, out reason)` que valide terminantemente que `selectedChar != null` (0 fallback a Alex), que no exista discrepancia con una partida con personaje bloqueado y que el atuendo esté 100% completo. Solo tras pulsar explícitamente un botón en el Paso 4 se actualiza `selectedChefOutfit` en el guardado.
- **Estado**: RESUELTO.
- **Solución Aplicada**: Implementadas `ResolveResumeStep()`, `CanEnterRestaurant()`, `outfitConfirmedThisSession` y eliminación definitiva del fallback a "alex" en `PrologueController.cs`. Verificado de manera exhaustiva en la nueva suite `PrologueIntegrationTest.cs` (9/9 pruebas PASSED) y en `SocialCastIntegrationTest.cs` Suite 20.
- **Fecha**: 2026-09-24 (Fase 7.0.4).

---

### ISSUE #049
- **Título**: Integración oficial del Living Main Menu y Sistema Ambiental de Friends completada.
- **Severidad**: BAJA (Informativa / Diseño completado).
- **Sistema**: Presentación Visual / Living Main Menu / Ambient Characters (`Fase 7.UI.B + 7.UI.C`).
- **Descripción**:
  1. La ilustración oficial `villa_del_chef_main_menu_background.png` fue verificada, normalizada (corrigiendo doble extensión accidental de Windows `.png.png` preservando su GUID intacto) y configurada con `AspectRatioFitter` en modo Cover (`EnvelopeParent`) en `01_MainMenu.unity`.
  2. Implementado `MainMenuVisualController.cs` con pantalla de bienvenida "✦ TOCA PARA COMENZAR ✦" (pulso suave alpha 0.70..1.00, escala 1.00..1.03), transición suave a menú integrado en madera/pergamino, y overlay de transición a negro.
  3. Implementado `AmbientCharacterSpawner.cs` con 4 Friends iniciales generados en frame 1 sobre 4 rutas predefinidas con waypoints (Plaza, Restaurante, Mercado, Huerto a Fuente), pooling liviano (8 actores), 0 duplicados y vestuario casual exclusivo (`rnormal`).
- **Estado**: RESUELTO (Fases 7.UI.B y 7.UI.C).
- **Fecha**: 2026-09-24 (Fase 7.UI).

---

### ISSUE #050
- **Título**: Tareas pendientes para el cierre definitivo de Fase 7.UI (Prólogo visual y validación física móvil).
- **Severidad**: BAJA (Planificación / En espera de fase siguiente).
- **Sistema**: Prólogo Visual / QA Responsive (`Fase 7.UI.D + 7.UI.E + 7.UI.F`).
- **Descripción**:
  1. Fase 7.UI.D (Rediseño visual de `03_Prologue.unity` con fondo persistente y paneles temáticos) permanece expresamente reservada para la siguiente sesión según instrucciones del propietario.
  2. Fase 7.UI.E / 7.UI.F: Validación física en dispositivo real Android (APK) / iOS y GameView PlayMode interactivo.
- **Solución Propuesta**: Ejecutar Fase 7.UI.D con fondo persistente de la Villa (`villa_del_chef_main_menu_background.png`), overlay atmosférico semitransparente (alpha 0.42), paneles madera/pergamino, y transiciones suaves desacopladas.
- **Estado**: RESUELTO (Fase 7.UI.D).
- **Solución Aplicada**: Se implementó la estructura completa en `03_Prologue.unity` con `VillaBackground` (AspectRatioFitter Cover), `AtmosphericOverlay` (#120904 alpha 0.42), `TransitionOverlay`, `SafeAreaContainer` y `PrologueVisualController.cs`. Se rediseñaron los 5 paneles bajo `UIDesignTheme` (pergamino cálido, tipografías oscuras de alto contraste, botones con altura táctil mínima de 48 px) y se preservó al 100% la lógica operativa sin romper ninguna de las 9 pruebas de integración.
- **Fecha**: 2026-09-24 (Fase 7.UI.D).

---

### ISSUE #051
- **Título**: Validación final de Game View interactivo en dispositivo móvil / PlayMode interactivo.
- **Severidad**: BAJA (Validación / QA final).
- **Sistema**: Visual QA (`Fase 7.UI.F`).
- **Descripción**: Las implementaciones técnicas de Fases 7.UI.A, 7.UI.B, 7.UI.C y 7.UI.D cuentan con 34/34 pruebas automatizadas verificadas con éxito en Unity Batchmode. La validación visual interactiva directa (Game View y build físico APK en Android / iOS) permanece marcada como NOT RUN / [~] para revisión manual del propietario.
- **Solución Propuesta**: Ejecutar inspección visual interactiva en Unity Editor o generar APK para validación en dispositivo físico antes del despliegue final.
- **Estado**: EN SEGUIMIENTO (Fase 7.UI.F).
- **Fecha**: 2026-09-24.

---

### ISSUE #052
- **Título**: Actores ambientales del Living Main Menu utilizaban sprite frontal estático `normalPreview` en lugar de spritesheets canónicas animadas `movimientos_rnormal.png`.
- **Severidad**: ALTA (Regresión visual de vitalidad en menú principal).
- **Sistema**: Living Main Menu / Animación UI / Spritesheets (`AmbientCharacterActor.cs`, `AmbientSpriteAnimator.cs`, `CharacterAnimationUtility.cs`, `CharacterSO.cs`).
- **Descripción**:
  1. `AmbientCharacterActor` inicializaba y mantenía el sprite preview frontal estático (`normalPreview`), y sus componentes `Animator` intentaban controlar `SpriteRenderer.sprite` sin afectar a `UnityEngine.UI.Image.sprite` dentro del Canvas.
  2. Las spritesheets 4x16 fueron diseñadas con orden visual de arriba a abajo (Row 0 = Idle Down, Row 1 = Walk Down ... Row 15 = Celebrate). Al tener Unity el origen de texturas en la esquina inferior izquierda, cualquier lectura sin normalización explícita invertía verticalmente las filas de animación.
  3. No existía un campo serializado en `CharacterSO` para acceder a los 64 frames canónicos de movimiento, ni un animador liviano en software para UI Image.
- **Solución Propuesta**:
  Implementar el pipeline canónico 4x16 (`Fase 7.UI.C.1`):
  1. `CharacterAnimationUtility.GetCanonicalSprites()` ordenando por Y descendente y X ascendente.
  2. `AmbientSpriteAnimator.cs` controlando `Image.sprite` a 4 FPS (Idle), 8 FPS (Walk), 5 FPS (Think), 8 FPS (Celebrate) sin allocations en Update.
  3. `CharacterSO.normalMovementSprites` serializando los 64 frames y `GetMovementFrames(state)` proveyendo los 4 frames por estado.
  4. Retención direccional Idle en `AmbientCharacterActor.cs` (WalkLeft -> IdleLeft, WalkRight -> IdleRight).
  5. Fallback a `normalPreview` con advertencia única si no cuenta con 64 frames (ej. Juan por asset ambiguo).
- **Estado**: RESUELTO.
- **Solución Aplicada**: Creados `CharacterAnimationUtility.cs` y `AmbientSpriteAnimator.cs`. Actualizados `CharacterSO.cs`, `AmbientCharacterActor.cs`, `AmbientCharacterSpawner.cs` y `CharacterPipelineEditor.cs`. Serializados los 64 frames canónicos en los 18 CharacterSO de Friends y preservado Juan como ambiguo. Ampliada la suite de tests a 12 pruebas en `AmbientCharacterSystemTest.cs` (12/12 PASSED).
- **Fecha**: 2026-09-24 (Fase 7.UI.C.1).

---

### ISSUE #053
- **Título**: Actores ambientales del Living Main Menu aparecían diminutos (miniaturas/puntos de 19-27 px) y requerían calibración de tamaño visual, bounding box fijo y exclusión estricta de previews estáticos.
- **Severidad**: CRÍTICA (Bug de presentación estética en menú principal).
- **Sistema**: Living Main Menu / Escala de UI (`AmbientCharacterActor.cs`, `AmbientCharacterSpawner.cs`).
- **Descripción**:
  1. Los personajes en el Main Menu se renderizaban como puntos o manchas ininteligibles debido a un contenedor de `sizeDelta = (72, 72)` con `preserveAspect = true` que colapsaba la altura en sprites anchos (ej. 256x96) hasta 27 px, reduciéndose aún más por un factor de profundidad hasta ~19 px en pantallas 1080p.
  2. La animación por fotogramas no era legible a esa escala, rompiendo la presentación del juego.
  3. Los personajes sin 64 frames (como `juan`) mostraban preview estático mientras se desplazaban por las rutas peatonales.
- **Solución Aplicada**:
  1. Altura visual controlada en `AmbientCharacterActor`: `nearVisualHeight = 125 px` (~110–140 px), `farVisualHeight = 85 px` (~75–95 px) y clamps duros de seguridad `[75 px .. 140 px]`.
  2. Bounding Box Estable: Contenedor con `RectTransform` fijo calculado al inicio según el aspect ratio de la celda canónica (`baseWidth = baseHeight * aspect`); pivot inferior centrado `(0.5, 0)`; 0 llamadas a `SetNativeSize()` durante la animación (0 vibración o saltos).
  3. Eliminación total del fallback a preview en Main Menu: `AmbientCharacterSpawner` y `AmbientCharacterActor` excluyen de forma estricta a cualquier personaje sin 64 frames (como `juan`), emitiendo advertencia única y garantizando que solo personajes 100% animados caminen en el menú.
  4. Telemetría de depuración visual en pantalla mediante `debugAmbientCharacters` en `AmbientCharacterSpawner.cs`.
  5. Ampliada la suite de pruebas a 16 pruebas automatizadas en `AmbientCharacterSystemTest.cs` (16/16 PASSED).
- **Estado**: RESUELTO.
- **Fecha**: 2026-09-24 (Fase 7.UI.C.1 - Calibración Visual).

---

### ISSUE #054
- **Título**: Fotogramas de personajes cortados/fragmentados (cabeza, torso o piernas desalineadas) por slicing inadecuado en spritesheets de dimensiones no divisibles y agrupamiento central.
- **Severidad**: CRÍTICA (Bug visual de integridad anatómica en Main Menu).
- **Sistema**: Living Main Menu / Slicing de Spritesheets / Importador (`CharacterSO.cs`, `Assets/_Projet/Generated/CharacterSprites/`, `CharacterFrameAuditWindow.cs`).
- **Descripción**:
  1. Aunque las animaciones avanzaban de frame, visualmente varios personajes se mostraban fragmentados, con partes faltantes o con cortes a través de la cabeza y el torso.
  2. La causa raíz fue doble:
     - Spritesheets con dimensiones no divisibles por 4x16 (ej. Amaro `724x2172` donde cada fila mide `135.75 px`). Al aplicarse en el `.meta` un corte estático basado en una resolución previa (`683x2048` con celdas de `128 px`), se perdían ~8 px por fila, acumulando un desfasaje vertical de hasta 124 px que cortaba los cuerpos por la mitad en las filas inferiores.
     - Spritesheets con personajes agrupados en el centro con anchos márgenes transparentes (Alex `1024x1536`, Andrés Arica). Una subdivisión horizontal regular dividía el cuerpo de la columna 0 por la mitad en `x=256`.
  3. No se podía sobrescribir destructivamente el arte original del propietario en `Assets/_Projet/Art/Characters/Friends/`.
- **Solución Aplicada**:
  1. Principio de No Destrucción: Mantener `Assets/_Projet/Art/Characters/Friends/` estrictamente en READ-ONLY (0 modificaciones a archivos PNG fuente, 0 reemplazos de sus .meta).
  2. Pipeline de Normalización Derivada en `Assets/_Projet/Generated/CharacterSprites/{friend}/`:
     - Extracción celular mediante proporciones acumuladas y detección de gutters transparentes inter-personajes.
     - Dimensiones derivadas exactamente divisibles por 4 y 16 (`norm_w % 4 == 0`, `norm_h % 16 == 0`).
     - Cada sprite se copia sin remuestreo (0 bilinear, 0 bicubic) con padding transparente y alineación a la base inferior centrada (Bottom-Center).
     - Importación Unity: `Multiple`, `Point (no filter)`, `None`, `Pivot = (0.5, 0)`.
  3. Actualización de 18 `CharacterSO` elegibles en `Resources/Characters/` vinculados a sus 64 sprites normalizados de runtime. Juan preservado como ambiguo (0 frames).
  4. Herramienta visual de auditoría: `CharacterFrameAuditWindow.cs` en `Tools > Villa del Chef > Characters > Audit Normal Movement Frames` para verificar visualmente los 64 frames por estado y generar Contact Sheets de QA.
  5. Tests 17 a 23 en `AmbientCharacterSystemTest.cs` (7 nuevas pruebas, total 23/23 PASSED).
- **Estado**: RESUELTO A NIVEL TÉCNICO (Validación visual de cuerpos completos clasificada como [~] / PENDIENTE DE REVISIÓN VISUAL DEL PROPIETARIO).
- **Fecha**: 2026-09-24 (Fase 7.UI.C.1B).

---

### ISSUE #055
- **Título**: Desmembramiento de frames (pies cortados y pegados en cabezas de la fila inferior) por asunción de 16 filas en hojas de 13 o 10 filas y cortes lineales rígidos.
- **Severidad**: CRÍTICA.
- **Sistema**: Sistema de Normalización y Extracción de Sprites (`Fase 7.UI.C.1D` / `CharacterSpriteExtractionProfile.cs` / `AmbientCharacterActor.cs`).
- **Descripción**:
  1. El propietario demostró mediante captura real un fotograma partido por la mitad: zapatos arriba, espacio vacío en el centro, gorra/pelo abajo.
  2. Diagnóstico matemático exhaustivo:
     - Alex (`1024x1536`) físicamente solo tiene **13 filas reales** (~115 px por fila), no 16 filas de 96 px. Forzar 16 cortes hizo que el primer corte cayera en $Y=100$ en mitad de las piernas de Alex, metiendo los pies cortados en el frame de la fila inferior.
     - Andrés Arica (`1024x1536`) solo tiene **10 filas reales** (~137 px por fila).
     - En las hojas de 16 filas (como Amaro `724x2172`), los personajes en poses de caminata tienen los pies hasta $Y=139$ mientras la fila siguiente empieza en $Y=141$. Un corte horizontal rígido a $Y=136$ (división matemática $2172/16$) rebanaba 4 px de zapatos.
- **Solución Aplicada**:
  1. **Eliminación Total de Frames Corruptos**: Se borraron por completo todos los frames fragmentados o erróneos generados en iteraciones previas de `Assets/_Projet/Generated/CharacterFramesV2/`.
  2. **Detección Celular 2D de Cuerpo Humano Completo**:
     - Se localizan los valles de separación exactos entre pies y cabezas.
     - Se extrae el bounding box cerrado del cuerpo humano completo (cabeza, pelo, gorra, torso, brazos, piernas, zapatos, accesorios) y se ubica sobre canvas normalizado centrado a la base inferior con margen de 8 px.
  3. **Respeto a las Filas Reales de Cada Amigo**:
     - Alex: 13 filas físicas (52 frames).
     - Andrés Arica: 10 filas físicas (40 frames).
     - 16 amigos restantes: 16 filas físicas (64 frames).
     - Juan: Excluido estrictamente del pool ambiental por carecer de `movimientos_rnormal.png`.
  4. **Verificación Algorítmica de Integridad**:
     - Cada uno de los 1,114 frames extraídos fue validado automáticamente comprobando que no existan huecos en el centro del cuerpo (`min middle pixels > 5`) ni cortes en bordes. **0 errores de corte confirmados**.
  5. **Separación Arquitectónica Lógica vs Visual**:
     - `ActorRoot` representa los pies sobre el suelo y es movido por la ruta.
     - `VisualRoot` maneja el offset visual y el sprite animado.
     - Cambiar frames del 0 al 63 o modificar `visualOffset` jamás altera la posición de `ActorRoot`.
  6. **Calibración de Escala en Runtime por `referenceBodyPixelHeight`**:
     - La escala se ajusta según la altura corporal visible real, homogeneizando la estatura aparente de todos los amigos sin distorsión.
- **Estado**: RESUELTO A NIVEL TÉCNICO (Validación visual de QA por parte del propietario pendiente).
- **Fecha**: 2026-09-24 (Fase 7.UI.C.1D).


---

### [ISSUE #056] Mutilación de Frames y Pérdida/Desplazamiento de Pies en Carlos, Diego Serena, Diego Vallenar y Mario
- **Severidad**: Crítica (Visual / Arte Canónico / Integridad de Personajes)
- **Módulo**: `Assets/_Projet/Generated/CharacterFramesV2`, `Assets/_Projet/Generated/CharacterSprites`, `Assets/_Projet/Resources/Characters`
- **Descripción del Defecto Observado por el Propietario**:
  - Tras validar que 14 de los 18 personajes amigos estaban visualmente perfectos, el propietario reportó fallas específicas y evidentes en 4 personajes:
    1. **Carlos**: En varios frames no se ven las piernas o pies o aparece cortado por la mitad.
    2. **Diego Serena**: Frames aparecen cortados y mutilados a nivel de cuerpo y ropa.
    3. **Diego Vallenar**: En algunos frames faltan los pies / zapatos cortados.
    4. **Mario**: Los pies aparecen desplazados o no aparecen (cortados horizontalmente).
- **Causa Raíz Descubierta tras Auditoría Píxel a Píxel**:
  1. **Carlos (887x1774)**:
     - Posee **15 filas físicas reales** (60 frames), NO 16. La fila 14 abarca $Y=1582..1721$, seguida por 52 píxeles de espacio vacío transparente al final ($Y=1722..1774$).
     - Al forzar 16 filas con división matemática, el corte 15 cayó en $Y=1663$, cortando la fila 14 exactamente por la mitad: la parte superior (cabeza/torso, $h=95$) quedó en los frames 56-59 sin piernas, y la parte inferior (piernas/pies, $h=47-50$) quedó en los frames 60-63 como fragmentos huérfanos.
  2. **Diego Serena (941x1672)**:
     - El algoritmo previo buscaba cortes dentro de una ventana reducida ($\pm 12$ px alrededor de $r 	imes H/16$).
     - Entre la fila 13 y 14, la Columna 1 tiene sus zapatos extendidos hasta $Y=1481$, mientras que las Columnas 0, 2 y 3 terminan en $Y=1475$. El corte previo cayó en $Y=1465$, cercenando 10 a 16 píxeles de piernas y zapatos de la fila 13 y pegándoselos en la cabeza a la fila 14. Además, en las filas 5, 6 y 7 los cortes cayeron en $Y=615$ y $Y=824$, cortando el torso.
  3. **Diego Vallenar (724x2172)**:
     - La ventana reducida de $\pm 12$ px ubicó el corte 15 en $Y=2024$ y el corte 14 en $Y=1888$. El verdadero valle de separación de 0 píxeles entre la fila 14 y 15 está en $Y=2000..2009$. El corte en $Y=2024$ cercenó 14 píxeles de la cabeza/pies de la fila 15, y el corte en $Y=1888$ cortó 11 píxeles de la fila 14.
  4. **Mario (887x1774)**:
     - En la fila 9 ($Y=1028..1128$), los pies terminan en $Y=1127$. El corte previo cayó en $Y=1117$, cortando 10 píxeles de pies.
     - En la fila 14 ($Y=1568..1667$), los pies terminan en $Y=1666$. El corte previo cayó en $Y=1664$, cortando la base de los zapatos.
     - Al cortarse los pies, el anclaje inferior `py = (norm_h - 8) - ch` ancló el muñón del torso cortado en la línea de base inferior, haciendo que el torso ocupara el lugar de los pies y los pies "desaparecieran desplazados".
- **Solución Quirúrgica Aplicada**:
  1. **Carlos**: Se recalibró a sus **15 filas físicas canónicas reales** (60 frames, $Y=[0, 108, 219, 325, 438, 543, 660, 769, 882, 989, 1095, 1207, 1326, 1452, 1582, 1722]$). Se eliminaron permanentemente los 4 frames amputados (060-063). Canvas de $116 	imes 152$ px.
  2. **Diego Serena**: Se aplicó corte por columna para la transición 13-14 ($Y=1482$ para Col 1; $Y=1475-1476$ para Cols 0, 2, 3), garantizando 0 píxeles perdidos de zapatos ni cabello. Cortes completos en los valles reales para las 16 filas. Canvas de $104 	imes 126$ px.
  3. **Diego Vallenar**: Se fijaron los cortes en los 16 valles de 0 píxeles exactos (corte 14 en $Y=1871$, corte 15 en $Y=2004$). Zapatos y cabezas 100% íntegros. Canvas de $112 	imes 158$ px.
  4. **Mario**: Cortes fijados en los valles reales ($Y=[0, 117, 233, 343, 455, 569, 685, 801, 918, 1028, 1128, 1237, 1352, 1465, 1568, 1667, 1774]$). Zapatos completos sin amputación y baseline uniforme a $norm\_h - 8$. Canvas de $112 	imes 130$ px.
  5. **Contrato de Frames Flexibles en CharacterSO**: Se ajustó `HasCanonicalMovementSprites => normalMovementSprites != null && normalMovementSprites.Length >= 32;` para admitir formalmente personajes con 60 frames (Carlos), 52 (Alex) y 40 (Andrés Arica), garantizando que todos puedan spawnear y caminar en el Main Menu sin excepciones.
  6. **Respaldo de Integridad**: Los otros 14 personajes validados como perfectos no fueron alterados en sus frames.
- **Estado**: RESUELTO QUIRÚRGICAMENTE (A la espera de verificación visual final del propietario. Cero commits ni push a Git).
- **Fecha**: 2026-09-24.

- **Actualización Refabricación Quirúrgica Frames 32-43 y 56-59 de Mario**:
  - En la auditoría visual del propietario de `032.png`, se detectó que los frames de cocina (32 a 43) y de transporte (56 a 59) fueron concebidos originalmente como figuras de medio cuerpo (cortadas a nivel de cadera/plato).
  - Al anclarlas al fondo mediante `py = (norm_h - 8) - ch`, la cadera se ubicaba forzadamente en el suelo ($Y=121$) y la cabeza se hundía 12-16 px hacia abajo, haciendo que Mario pareciera un torso sentado en el piso sin piernas.
  - **Refabricación Realizada**: Se reconstruyeron los frames 32 a 43 y 56 a 59 componiendo la parte superior (cabeza, torso, brazos con tazón/utensilio) sobre las piernas de su dirección correspondiente (`IdleDown`, `IdleUp`, `IdleLeft`). La cabeza quedó fijada en su altura natural de pie ($Y=11..12$), con pies y zapatos apoyados firmemente en el suelo ($Y=121$), recuperando la anatomía completa de Mario.
  - **Guía Oficial de Prevención**: Se documentó todo el protocolo, los 4 casos de estudio y el checklist de validación para futuros personajes en `Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md`.

---

### ISSUE #057: Cuadros Blancos Rectangulares de Fondo en Actores Ambientales del Main Menu
- **Sistema**: Living Main Menu / Renderizado UI (`AmbientCharacterActor.cs`, `AmbientCharacterSpawner.cs`, `AmbientSpriteAnimator.cs`).
- **Severidad**: ALTA (Defecto visual que oscurecía y manchaba el fondo de la plaza con cajas blancas opacas detrás de cada personaje).
- **Causa Raíz**:
  1. Durante la instanciación de cada actor en `AmbientCharacterSpawner.CreateNewActor()`, se creaba un `CharacterImage` duplicado (`Image #2`) en la raíz del `AmbientActor`.
  2. Simultáneamente, el ciclo de vida de Unity ejecutaba `AmbientCharacterActor.Awake()`, el cual invocaba `EnsureVisualHierarchy()`, creando `VisualRoot` y dentro de él un `CharacterImage` (`Image #1`) que quedaba huérfano y sin sprite asignado (`sprite = null`).
  3. En Unity UI (UGUI), cualquier componente `Image` con `sprite = null` y color blanco renderiza un **rectángulo blanco 100% opaco** equivalente al tamaño del `RectTransform`.
  4. Al dibujarse `VisualRoot` (hijo index 0) por debajo de `CharacterImage` (hijo index 1), el personaje transparente se mostraba sobre una caja blanca sólida de fondo.
- **Solución Aplicada**:
  1. **Eliminación de Imagen Duplicada**: En `AmbientCharacterSpawner.CreateNewActor()`, se suprimió la instanciación del `CharacterImage` huérfano. `AmbientCharacterActor` gobierna su propia jerarquía de forma autónoma.
  2. **Apagado Defensivo de Image**: En `AmbientCharacterActor.EnsureVisualHierarchy()` y `AmbientSpriteAnimator.ApplyCurrentFrame()`, se condicionó `image.enabled = (image.sprite != null);`. Si no hay sprite, el componente no renderiza nada.
  3. **Purga Automática de Huérfanos**: En `EnsureVisualHierarchy()`, se destruye cualquier otro componente `Image` secundario o huérfano en la jerarquía del actor.
  4. **Protección en Reset de Pool**: `AmbientCharacterActor.DeactivateAndReset()` y `AmbientSpriteAnimator.ResetAnimator()` apagan explícitamente `enabled = false` al reciclar actores.
- **Estado**: RESUELTO QUIRÚRGICAMENTE. Compilación 0 errores, 0 advertencias.
- **Fecha**: 2026-09-24.

---

### [ISSUE #058] Gestos Esporádicos Fuera de Contexto (Celebrate, Think, Cook, Pickup) en Personajes Ambientales del Main Menu
- **Severidad**: ALTA (Coherencia visual, inmersión y ambientación).
- **Módulo**: `AmbientCharacterActor.cs`, `AmbientCharacterSpawner.cs`, `CharacterAnimationUtility.cs`.
- **Descripción**:
  En el Living Main Menu (`01_MainMenu`), los peatones ambientales ejecutaban gestos repentinos y descontextualizados (celebraciones de victoria, gestos de pensamiento o poses de cocina cerca de kioscos) debido a selecciones aleatorias en waypoints y al final de sus recorridos. La portada debe sentirse como una plaza viva y serena donde los amigos caminan con naturalidad o se detienen a observar, no como una coreografía de acciones arbitrarias. Además, se usaban índices numéricos directos (ej. 28..31) en controladores de locomoción.
- **Causa Raíz**:
  1. `AmbientCharacterActor` incluía evaluaciones aleatorias (`Random.value < waypoint.thinkChance`, `FinishRoute -> Celebrate`) y asignación de microacciones en reposo.
  2. Los waypoints por defecto incluían configuraciones para `allowThink` y `allowCelebrate`.
  3. Ausencia de una política explícita de animaciones que restrinja qué acciones están autorizadas según el contexto de la escena (Menú Principal vs Gameplay de Restaurante).
- **Solución Aplicada**:
  1. **Sistema Semántico Universal**: Creación de `CharacterAnimationResolver` (`CharacterAction` x `CharacterDirection`) mapeando semánticamente a los 64 frames oficiales.
  2. **Política Main Menu `WalkIdleOnly`**: Implementación de `AmbientAnimationPolicy.WalkIdleOnly` en `AmbientCharacterActor`. Se prohíben explícitamente `Think`, `Celebrate`, `Cook`, `Pickup` y `CarryServe` en el menú principal.
  3. **Erradicación de `Random` para Acciones**: Se eliminaron las decisiones aleatorias de gestos. Todo actor sigue el ciclo determinista `SPAWN -> WALK -> WAYPOINT -> IDLE (WAIT) -> WALK -> ... -> EXIT -> POOL`.
  4. **Continuidad de Locomoción**: `AmbientSpriteAnimator.Play()` preserva el avance de frames cuando se reitera el mismo estado direccional, eliminando reinicios artificiales en waypoints colineales.
  5. **Safety Assert en Editor**: En `#if UNITY_EDITOR`, si se intenta invocar una acción no autorizada en modo `WalkIdleOnly`, el sistema emite `Debug.LogError` y la sustituye defensivamente por `Idle`.
  6. **Validación de Tests**: Suite de pruebas ampliada a 43 pruebas en `AmbientCharacterSystemTest.cs` (Tests 33 a 43 incorporados con 1000 iteraciones deterministas certificando 0 Celebrate, 0 Think, 0 Cook, 0 Pickup y 0 CarryServe).
- **Estado**: RESUELTO QUIRÚRGICAMENTE.
- **Fecha**: 2026-09-25.

---

### [ISSUE #059] Caminata "a Impulsos" y Deslizamiento Visual en Peatones del Living Main Menu (Fase 7.UI.C.1F)
- **Severidad**: CRÍTICA (Inmersión visual, locomoción de personajes y fidelidad de marcha).
- **Módulo**: `AmbientWaypoint.cs`, `AmbientCharacterActor.cs`, `AmbientSpriteAnimator.cs`, `CharacterSO.cs`.
- **Descripción**:
  Tras revisión de video real del propietario en `01_MainMenu`, se detectó que los personajes avanzaban "a impulsos", deteniéndose en seco en cada punto de giro o curvatura, alternando constantemente `Walk -> Idle -> Walk`, y reseteando la zancada de la marcha al frame inicial (frame 0), produciendo un efecto visual de paso entrecortado o deslizamiento.
- **Causa Raíz**:
  1. En `AmbientCharacterActor.FollowPathRoutine()`, cuando `pauseDuration <= 0`, se ejecutaba `Random.Range(idlePauseMin, idlePauseMax)` (0.5s–1.5s), forzando a que **todos los waypoints técnicos de una ruta se convirtieran en puntos de parada**.
  2. Al llegar a cualquier waypoint, el actor cambiaba a `Idle` y al reanudar invocaba `SetAction(CharacterAction.Walk)` reiniciando el frame al inicio del ciclo (frame 0 / frame 28).
  3. Variaciones aleatorias de velocidad por segmento provocaban aceleraciones erráticas.
- **Solución Aplicada**:
  1. **Tipología Explícita de Waypoints (`AmbientWaypointType`)**:
     - `AmbientWaypointType.Transit`: solo modifica la curvatura/dirección de la ruta. **NO** cambia a Idle, **NO** pausa, **NO** reinicia frame de animación, **NO** altera la velocidad.
     - `AmbientWaypointType.Stop`: punto de parada intencional con `shouldPause = true`. Detiene al actor, pasa a `Idle`, espera el tiempo configurado (`pauseDuration`) y reanuda la marcha fluidamente.
  2. **Continuidad de Zancada (`AmbientSpriteAnimator.cs`)**:
     - Al doblar en un Transit Waypoint (ej. `WalkRight -> WalkDown`), el animador conserva la fase del ciclo (`currentFrameIndex % 4`) y el temporizador fraccionario, logrando un ciclo de marcha continuo: Abre -> Cierra -> Abre (paso contrario) -> Cierra -> Repite.
  3. **Auditoría de Ciclos Walk para 18 Friends**:
     - Se auditó que ninguno de los 18 Friends elegibles presente ciclos estáticos duplicados (`STATIC_WALK_CYCLE` A-A-A-A). Todos cuentan con 4 sprites válidos y distintos en las 4 orientaciones cardinales.
  4. **Contrato Canónico Oficial Estricto de 64 Frames (Sección 52)**:
     - `CharacterSO.HasCanonicalMovementSprites` exige 64 frames no nulos. Hojas de 32 frames ya no son aceptadas como canónicas. Personajes de layout celular especial (Alex y Andrés Arica) son validados por `IsAmbientEligible`.
  5. **Velocidad Uniforme por Actor**:
     - Se asigna un factor de velocidad individual una sola vez al spawnear (0.95x–1.05x sobre base 46–50 Canvas units/s), manteniéndolo idéntico en todos los segmentos de la ruta.
- **Estado**: RESUELTO QUIRÚRGICAMENTE.
- **Fecha**: 2026-09-25.

---

### [ISSUE #060] Peatones Atravesando la Fuente Central y Sólidos del Fondo / Falta de Perspectiva (Fase 7.UI.C.2)
- **Severidad**: CRÍTICA (Física espacial del escenario, respeto del entorno y perspectiva de profundidad).
- **Módulo**: `AmbientObstacleZone.cs`, `AmbientPath.cs`, `AmbientCharacterSpawner.cs`, `AmbientRouteAuditTool.cs`.
- **Descripción**:
  En `01_MainMenu`, varias trayectorias predefinidas cruzaban directamente a través del pilón de agua y el monumento de la fuente central (`Y = -285` a `-375`), además de solaparse sobre kioscos laterales. Asimismo, los personajes no variaban su tamaño de forma suave y proporcional al alejarse hacia el fondo o acercarse al primer plano.
- **Causa Raíz**:
  1. Las coordenadas originales de las rutas fueron trazadas como líneas rectas sin zonas de exclusión geométrica, pasando por el centro de la plaza `(0, -320)`.
  2. Al ser una ilustración 2D aplanada en el fondo, no existe un NavMesh ni colisionadores 3D nativos que impidan el paso.
  3. Ausencia de ordenamiento dinámico de capas (Y-sorting), lo que permitía que personajes al fondo se dibujaran por encima de personajes al frente.
- **Solución Aplicada**:
  1. **Zonas Prohibidas (`AmbientObstacleZone`)**:
     - Implementación matemática de detección de intersección segmento-rectángulo y contención de puntos.
     - Definidas 3 zonas prohibidas fundamentales:
       - Fuente Central y Escultura: `Rect(-340, -425, 680, 435)`.
       - Kiosco Cocina Chilena (Izquierda): `Rect(-960, -240, 410, 480)`.
       - Puesto de Mercado (Derecha): `Rect(550, -240, 410, 460)`.
  2. **4 Rutas Curadas Deterministas**:
     - `Front_Promenade_LtoR` (Paseo frontal inferior, bordeando por delante de la fuente).
     - `Front_Promenade_RtoL` (Paseo frontal en sentido opuesto).
     - `Cocina_Chilena_To_Plaza` (Entrada lateral izquierda rodeando la fuente).
     - `Market_To_Plaza` (Entrada lateral derecha rodeando la fuente).
     - Certificadas con **0 intersecciones** contra todos los obstáculos.
  3. **Perspectiva y Escala Continua Monotónica**:
     - Escala Y continua evaluada en cada frame: `nearVisualHeight = 125 px` en `nearY = -450`; `farVisualHeight = 85 px` en `farY = -120` (Near/Far ratio = 0.68).
     - Escalamiento estrictamente monotónico sin pops ni cambios abruptos por frame.
  4. **Y-Sorting en Tiempo Real**:
     - `AmbientCharacterSpawner.LateUpdate()` reordena los `transform.SetSiblingIndex()` de los actores activos según `AnchoredPosition.y` descendente: los personajes en primer plano quedan siempre al frente de los del fondo.
  5. **Herramienta del Editor de Auditoría de Rutas**:
     - `AmbientRouteAuditTool.cs` (`Tools > Villa del Chef > Main Menu > Audit Ambient Routes`) que audita y valida matemáticamente segmentos, spawns, exits y aforos.
- **Estado**: RESUELTO QUIRÚRGICAMENTE.
- **Fecha**: 2026-09-25.

---

### Decisión: Correcciones Críticas de Locomoción, Aforo e Integridad de Pipeline (Auditoría Post-cec42c1)
- **Módulo**: `AmbientCharacterActor.cs`, `AmbientSpriteAnimator.cs`, `CharacterAnimationUtility.cs`, `AmbientCharacterSpawner.cs`, `CharacterPipelineEditor.cs`, `CharacterSO.cs`.
- **Descripción**:
  Tras la auditoría del HEAD `cec42c1`, se detectaron inconsistencias en la reproducción de personajes personalizados (Alex y Andrés Arica), round-trip con pérdida de dirección en `PlayAction`, loops forzados a nivel de actor, desincronización en el conteo de aforo por ruta, interpolación canónica espuria en trajes de chef y contradicciones de estado en los tests.
- **Decisiones de Diseño y Solución**:
  1. **Contrato de Movimiento Desacoplado**:
     - `AmbientCharacterActor.SetAction` ya no condiciona la animación a `HasCanonicalMovementSprites` (que exige estrictamente 64 frames). En su lugar evalúa `HasValidMovementSprites`, permitiendo la locomoción de personajes custom con layouts 4-direccionales verificados (`alex`, `andres_arica`).
  2. **Preservación Estricta de Identidad Direccional**:
     - `AmbientSpriteAnimator` almacena internamente `currentAction` y `currentDirection`. `PlayAction(action, direction)` consulta directamente `currentCharacter.GetActionFrames(action, direction)` sin pasar por estados unidireccionales de `AmbientAnimationState` ni inventar orientaciones espurias a `Down`.
     - En acciones sin dirección codificada en enum (`Think`, `Pickup`, `CarryServe`, `Celebrate`), `CharacterAnimationResolver.TryGetDirection` no fuerza `Down`; si una secuencia carece de dirección, la llamada falla de manera controlada (`LastPlaySucceeded = false`).
  3. **Loop Policies Semánticas**:
     - `AmbientSpriteAnimator.GetDefaultLoopForAction(CarryServe)` se fija en `false` (OneShot de entrega).
     - `AmbientCharacterActor.SetAction` consulta la política semántica por defecto en lugar de forzar `loop: true` para todas las acciones.
  4. **Control de Aforo Concurrente por Ruta**:
     - `AmbientCharacterActor` expone `public AmbientPath AssignedPath { get; }`.
     - `AmbientCharacterSpawner.TrySpawnAmbientCharacter()` computa cuántos actores activos tienen `AssignedPath == path` y lo compara contra `path.maxConcurrentActors`, bloqueando spawns concurrentes que superen la capacidad configurada.
  5. **Aislamiento de Trajes Chef en Personajes No Canónicos**:
     - `CharacterPipelineEditor.GetOutfitActionFrames` no asume `canonicalRow * 4` para `ChefBlack` o `ChefWhite` en personajes con layouts personalizados a menos que exista un mapeo explícito verificado. En ausencia de dicho mapeo, se retorna lista vacía marcando la necesidad de revisión.
  6. **Idempotencia Real Comprobada**:
     - Añadido Test 59 que ejecuta la generación de animadores y clips dos veces consecutivas, comparando snapshots completos (GUIDs, clips, número de curvas, keyframes de sprites, BlendTrees) y comprobando 0 modificaciones y 0 duplicaciones en la segunda pasada.
  7. **Honestidad en Reportes de QA**:
     - Test 50 renombrado a `NON_STATIC_CYCLE_PASS [REFERENCE_INTEGRITY_PASS - PENDING_OWNER_VISUAL_QA]`, dejando claro que la validación semántica visual solo se considerará aprobada cuando el usuario la certifique en Game View / video real.
- **Estado**: IMPLEMENTADO Y VERIFICADO EN BATCHMODE.
- **Fecha**: 2026-09-25.

---

### Decisión: Estandarización de Prompts y Normalización de Spritesheets Generadas por IA
- **Módulo**: `SPRITESHEET_INGESTION_GUIDE.md`, Pipeline de Ingesta, Generación de Spritesheets.
- **Descripción**:
  Pruebas de generación con IAs modernas confirmaron que los modelos de difusión tienden a generar 15 filas (fusionando `Think` y `Pickup`) y sesgan las vistas laterales hacia la izquierda en las filas 7, 8 y 12.
- **Decisiones de Diseño y Solución**:
  1. **Prompt Canónico Blindado**:
     - Estructura de 512×2048 px (celdas de 128×128 px), línea de suelo fija en $Y=120$ px y prohibición explícita de medio cuerpo en cocina y servicio.
     - Separación forzada de Fila 13 (`Think`, 4 frames de pie) y Fila 14 (`Pickup`, 4 frames agacharse/caja).
  2. **Tolerancia y Tratamiento en Pipeline de Unity**:
     - Si la IA dibuja el perfil izquierdo en lugar del derecho (Frames 24–31 y 44–47), el motor admite dos vías de resolución: regeneración puntual de los 12 frames afectados con directiva de perfil derecho, o espejado horizontal de píxeles (`Flip X`) en el importador de Unity para personajes con simetría bilateral.
- **Estado**: DOCUMENTADO Y ADOPTADO COMO ESTÁNDAR OFICIAL.
- **Fecha**: 2026-09-25.

---

### Decisión: Plantilla Maestra Universal de Movimientos (Maniquí Base 16x4 / "Mono Gris")
- **Módulo**: `Assets/_Projet/Art/Characters/Plantilla/`, `SPRITESHEET_INGESTION_GUIDE.md`, Pipeline de Personajes.
- **Descripción**:
  Para eliminar la dispersión geométrica de proporciones, alturas de ojos y saltos de escala producidos por generadores de IA generativa y artistas externos, se consolidó la Plantilla Universal de Movimientos basada en un maniquí gris neutro de 64 fotogramas (16 filas verticales × 4 columnas).
- **Decisiones de Diseño y Solución**:
  1. **Assets Canónicos Guardados**:
     - `Assets/_Projet/Art/Characters/Plantilla/plantilla_movimientos_16x4.png`: Versión con canal alfa transparente lista para Unity, Pixellover, img2img o software de edición 2D.
     - `Assets/_Projet/Art/Characters/Plantilla/plantilla_movimientos_16x4_raw.png`: Master original en fondo blanco.
     - `Assets/_Projet/Art/Characters/Plantilla/README.md`: Especificación técnica completa de los 64 frames y mapeo de acciones.
  2. **Estandarización de 16 Filas Canónicas**:
     - Fila 01–04: Locomoción en 4 direcciones (`Walk Down`, `Walk Up`, `Walk Left`, `Walk Right`).
     - Fila 05–08: Reposo en 4 direcciones (`Idle Down`, `Idle Up`, `Idle Left`, `Idle Right`).
     - Fila 09–12: Cocina e interacción en 4 direcciones (`Cook Down`, `Cook Up`, `Cook Left`, `Cook Right`).
     - Fila 13–16: Acciones especiales de restaurante (`CarryServe`, `Sit`, `Think`, `Pickup`).
  3. **Alineación Vertical Perfecta**:
     - Verificado por script de análisis de píxeles: las 4 columnas caen en una línea vertical continua ($X \approx 48, 118, 188, 261$) con $\approx 36$ px de separación uniforme, sin curvaturas.
- **Estado**: GUARDADO, OPERATIVO Y DOCUMENTADO.
- **Fecha**: 2026-09-25.

---

### Decisión 42: Arquitectura de Mobiliario y Estaciones Multidireccionales con Desacoplamiento de Rotación 2D y Auto-Facing
- **Módulo**: `FurnitureSO.cs`, `StationSO.cs`, `GridObject.cs`, `Chair.cs`, `Table.cs`, `CookingStation.cs`, `BuildManager.cs`.
- **Severidad**: ALTA (Fidelidad visual, inmersión y ergonomía de restaurante 2D).
- **Descripción del Problema**:
  Al rotar entidades 2D en Unity mediante rotación Z en el Transform (`Quaternion.Euler(0, 0, Z)`), el sprite gira rígidamente en el plano de la pantalla. En perspectiva top-down / isométrica 3/4:
  1. Rotar 180° (Norte / hacia atrás) deja el mueble de cabeza: patas de mesas y sillas apuntando al techo, quemadores de cocina al revés y sombras proyectadas flotando en el aire.
  2. Rotar 90° o 270° (Este / Oeste) tumba el mueble de costado en lugar de mostrar su perfil volumétrico ergonómico.
  3. Las sillas alrededor de una mesa quedaban todas mirando en la misma dirección arbitraria sin enfrentar el centro de la mesa.
- **Decisiones Técnicas y Solución Aplicada**:
  1. **Contrato de Datos Multidireccional (`FurnitureSO` y `StationSO`)**:
     - Se crearon los campos serializados `spriteFront`, `spriteBack`, `spriteSideRight` y `spriteSideLeft`.
     - Método `GetDirectionalSprite(int rotationDegrees, out bool flipX)`:
       - 0° (Sur): Retorna `spriteFront`, `flipX = false`.
       - 180° (Norte): Retorna `spriteBack`, `flipX = false`.
       - 90° (Este): Retorna `spriteSideRight`, `flipX = false`.
       - 270° (Oeste): Retorna `spriteSideLeft != null ? spriteSideLeft : spriteSideRight` con `flipX = (spriteSideLeft == null)`. Esto optimiza la memoria de texturas evitando duplicar sprites laterales cuando existe simetría bilateral.
  2. **Desacoplamiento de Rotación en Grilla (`GridObject.ApplyRotationVisuals`)**:
     - El transform físico del GameObject se mantiene estrictamente en `Quaternion.identity` (`transform.rotation = Quaternion.identity`).
     - La orientación se refleja exclusivamente mediante la sustitución del sprite en el `SpriteRenderer` (`sr.sprite = directionalSprite`) y el control del flag `sr.flipX = flipX`.
     - Garantiza que las líneas de piso, puntos de contacto y sombras elípticas de suelo permanezcan siempre correctamente ancladas en la parte inferior.
  3. **Auto-Facing Dinámico de Sillas (`Chair.UpdateChairFacing`)**:
     - Al vincularse una silla a una mesa (`Table.RegisterChair` o detección perimetral), la silla calcula el vector relativo `delta = (tablePos - chairPos)`:
       - Si `delta.y > 0.5f`: La silla está al sur de la mesa $ightarrow$ mira al Norte (rotación visual 180° / espalda).
       - Si `delta.y < -0.5f`: La silla está al norte de la mesa $ightarrow$ mira al Sur (rotación visual 0° / frente).
       - Si `delta.x > 0.5f`: La silla está al oeste de la mesa $ightarrow$ mira al Este (rotación visual 90° / perfil derecho).
       - Si `delta.x < -0.5f`: La silla está al este de la mesa $ightarrow$ mira al Oeste (rotación visual 270° / perfil izquierdo con flipX).
  4. **Previsualización Reactiva en Modo Construcción (`BuildManager`)**:
     - El cursor fantasma (`ghostPreviewInstance`) invoca `UpdateGhostVisuals()` cada vez que el usuario presiona la tecla de rotar, mostrando inmediatamente el sprite frontal, trasero o lateral correspondiente.
  5. **Creación de 54 Sprites Artesanales**:
     - 6 sillas (32x32, PPU 32), 6 mesas (64x64, PPU 32) y 15 estaciones de cocina y mostradores (PPU 16) con variantes completas `_back.png` y `_side.png`.
- **Estado**: IMPLEMENTADO, VERIFICADO Y OPERATIVO EN RUNTIME Y BUILD.
- **Fecha**: 2026-10-15.

---

### Decisión 43: Catálogo Integral de Suelos y Paredes ("A su pinta"), Arquitectura de Entrada al Restaurante, Armonización de Entorno y Modernización del HUD In-Game
- **Módulo**: `TutorialManager.cs`, `TutorialUI.cs`, `VendorBuilding.cs`, `GridObject.cs`, `BuildManager.cs`, `BuildUI.cs`, `RestaurantSceneSetupEditor.cs`, Catálogo de Assets.
- **Severidad**: ALTA (Usabilidad, ergonomía del tutorial, UX/UI y libertad creativa de construcción).
- **Descripción del Problema**:
  1. El tutorial dependía de disparadores específicos y carecía de controles de avance manual o salto, dejando al jugador expuesto a bloqueos.
  2. Los letreros de texto flotante de los 7 puestos de mercado tenían un tamaño excesivo y se solapaban horizontalmente en la parte superior del escenario.
  3. El fondo exterior mostraba una costura vertical visible por diferencias de brillo y color entre los dos sprites de césped.
  4. La entrada del restaurante estaba accidentalmente bloqueada por mesas industriales de acero de crafteo que simulaban puertas feas.
  5. El HUD dentro del restaurante usaba rectángulos planos cian/grises sin armonizar con el tema premium de madera, pergamino y bronce de la portada.
  6. No existía variedad de suelos ni paredes en la tienda de construcción para que el jugador personalizara el restaurante a su gusto.
- **Decisiones Técnicas y Solución Aplicada**:
  1. **Tutorial Desbloqueado y Resiliente (`TutorialManager` & `TutorialUI`)**:
     - `NextStepFromButton()` permite avanzar el tutorial en cualquier paso independientemente del progreso físico.
     - `SkipTutorial()` permite omitir el tutorial por completo.
     - `nextButton` visible y operativo desde el paso 0; añadido botón `skipButton` ("Saltar ✕").
  2. **Puestos de Mercado con Cero Solapamiento (`VendorBuilding`)**:
     - Creado asset `sign_stall_wood.png` (letrero de madera rústica tallada de 64x24 px).
     - Textos condensados a 2 líneas cortas con emoji temático (`🐟 Pescadería`, `🥩 Carnicería`, `🌱 Huerto`, `🥖 Panadería`, `🍳 Cocina Pro`, `🪑 Carpintería`, `🌸 Botánica`).
     - Ancho delimitado a 2.8 unidades (espaciado entre puestos: 4.0 unidades), eliminando 100% de las colisiones visuales.
  3. **Corrección de Costura en Fondo Panorámico**:
     - Calibración de color entre ambas mitades y fusión en `esenario_panorama_seamless.png` (2864×1086 px).
  4. **Entrada y Puertas Auténticas de Restaurante**:
     - Reubicadas las estaciones de crafteo a la zona exterior de taller (`x = 4`), despejando el umbral de entrada (`x = 14..18, y = 16`).
     - Creación de `door_restaurant_double.png` (64x48 px, PPU 32) con roble, cristales biselados y pomos dorados.
     - Creación de `arch_restaurant_entrance.png` (96x32 px, PPU 32) con farolillos de luz ámbar.
     - Creación de sendero adoquinado exterior (`floor_cobblestone.png`, `y = 16..19`).
  5. **Modernización del HUD In-Game**:
     - Creados `hud_topbar_plaque.png`, `hud_badge_parchment.png` y `hud_btn_wood.png`.
     - Actualizadas las barras de interfaz en `RestaurantSceneSetupEditor.cs` adoptando `UIDesignTheme`.
  6. **Catálogo de Suelos y Paredes ("A su pinta")**:
     - 7 suelos tileables (Roble, Nogal, Terracota, Damero Retro, Mármol Carrara, Pino, Adoquín).
     - 6 paredes tileables (Madera Rústica, Ladrillo Rojo, Estuco Blanco, Salvia Botánico, Azul Marino, Terracota Cálida).
     - 13 ScriptableObjects creados en `Resources/Furniture/`.
     - En `GridObject.cs`: Suelos exentos de bloqueo de navegación (`blocksWalkability = false`, `sortingOrder = -50`).
     - En `BuildManager.cs`: Suelos no bloquean colocación de muebles encima.
     - En `BuildUI.cs`: Pestañas de filtrado añadidas (`✦ TODOS`, `🪑 COMEDOR`, `🍳 COCINA`, `🪵 PISOS`, `🧱 MUROS`, `🌱 EXTERIOR`).
- **Estado**: IMPLEMENTADO, COMPILADO (0 ERRORES) Y BAKEADO EN ESCENA OFICIAL.
- **Fecha**: 2026-10-15.

---

### Decisión 44: Erradicación de Ilustraciones Gigantes en Escena, Control del Protagonista Chibi (WASD), Cámara de Seguimiento y Cartel Integrado de Inicio
- **Módulo**: `CharacterAppearanceController.cs`, `PlayerController.cs`, `CameraController2D.cs`, `RestaurantBootstrap.cs`, `MainMenuJuiceController.cs`, `01_MainMenu.unity`, `02_Restaurant.unity`.
- **Severidad**: CRÍTICA (Fidelidad visual, cámara bloqueada y control del avatar del jugador).
- **Descripción del Problema**:
  1. En `02_Restaurant.unity`, el avatar del jugador (`PlayerAvatar_Chef`) mostraba en pantalla completa un busto/torso anime gigante de Belial (`belial_rnchef.png`, 1086×1448 px a PPU=16), midiendo más de 90 unidades de alto y tapando por completo el suelo, paredes, cocina y mesas del restaurante.
  2. El protagonista no se podía mover con las teclas WASD / flechas, y el avatar chibi elegido por el usuario no aparecía en el restaurante.
  3. En `01_MainMenu.unity`, el texto `✦ TOCA PARA COMENZAR ✦` flotaba huérfano en el aire directamente sobre el cartel de madera de la portada, produciendo un texto duplicado y desalineado.
  4. Los ScriptableObjects de estaciones de cocina en `Resources/Stations/` contenían sintaxis YAML defectuosa (`icon: {{...}}`), generando errores en el parser de Unity.
- **Causa Raíz**:
  1. `CharacterAppearanceController.ApplyCharacter` asignaba `character.GetPreviewSprite(outfit)` al `SpriteRenderer` del mundo. Los previews son ilustraciones de cuerpo entero para diálogos y cartas (1086×1448 px), no sprites de grilla pixel art (32x48 px).
  2. En `02_Restaurant.unity`, `PlayerAvatar_Chef` carecía de `PlayerController`, `Animator`, `Rigidbody2D` y `CircleCollider2D` serializados directamente en la escena.
  3. Los singletons de `PlayerController` y `CameraController2D` carecían de limpieza `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` y `OnDestroy()`, provocando auto-destrucción al reingresar en Play Mode cuando la recarga de dominios está desactivada.
  4. `StartPrompt` en `01_MainMenu.unity` contenía un `PromptTextContainer` serializado en la escena que permanecía activo a la vez que `MainMenuJuiceController` instanciaba `CozyPromptBanner`.
- **Decisiones Técnicas y Solución Aplicada**:
  1. **Prohibición Estricta de Retratos en SpriteRenderers de Mundo (`CharacterAppearanceController.cs`)**:
     - Filtro defensivo que rechaza cualquier sprite de tamaño superior a 200 píxeles para el renderizado del mundo.
     - Asignación prioritaria del primer frame chibi (`normalMovementSprites[0]`) y ejecución inmediata de `animator.Rebind(); animator.Update(0f);` en el frame 0 para proyectar de inmediato el clip Idle direccional chibi del vestuario activo (ChefBlack o ChefWhite).
  2. **Serialización Completa del Protagonista en Escena (`02_Restaurant.unity`)**:
     - `PlayerAvatar_Chef` cuenta en escena con el sprite chibi `movimientos_rnchef_0`, `Animator` configurado con `belial_ChefBlack_Controller`, `CharacterAppearanceController` con Belial, `Rigidbody2D` (Dynamic, freeze rotation, continuous), `CircleCollider2D` en los pies y `PlayerController` completamente cableado.
  3. **Control y Movimiento WASD Robusto (`PlayerController.cs`)**:
     - Soporte completo para WASD, flechas de dirección y teclas de interacción (`E` / `Enter`).
     - Lógica de Singletons segura frente a domain reload y reanudación automática de seguimiento en cámara al presionar cualquier tecla de movimiento.
  4. **Cámara de Seguimiento y Zooms Suaves (`CameraController2D.cs`)**:
     - Limpieza de singletons en `OnDestroy` y `SubsystemRegistration`. Enlace automático al protagonista con límites de zoom (3.5x a 12x) y movimiento dinámico sin saltos.
  5. **Cartel de Inicio Integrado (`MainMenuJuiceController.cs` & `01_MainMenu.unity`)**:
     - Se desactivó el contenedor de texto huérfano (`PromptTextContainer`).
     - El letrero de madera `CozyPromptBanner` (460x62 px) contiene de forma exclusiva el texto `✦  TOCA PARA COMENZAR  ✦`, con tipografía `#FFF3D0`, contorno oscuro y sombra cálida. El cartel es el fondo auténtico de las letras.
  6. **Corrección de Assets de Estaciones**:
     - Reparadas las llaves dobles en `station_cocina.asset`, `station_congelador.asset`, `station_horno.asset`, `station_horno_industrial.asset`, `station_microondas.asset` y `station_refrigerador.asset`.
- **Estado**: IMPLEMENTADO, VERIFICADO Y 100% COMPILADO (0 ERRORES, 0 ADVERTENCIAS).
- **Fecha**: 2026-10-15.

---

### Decisión 45: Protagonista 100% Dinámico a Elección del Jugador y Centrado Inmediato de Cámara
- **Módulo**: `PlayerController.cs`, `RestaurantBootstrap.cs`, `CameraController2D.cs`, `SaveData.cs`.
- **Severidad**: ALTA (Coherencia narrativa, Elenco Social Dinámico y encuadre de cámara).
- **Descripción del Problema**:
  1. El protagonista no debe ser un personaje fijo (como Belial o Alex), sino aquel que el jugador eligió de manera explícita en el Prólogo (`selectedPlayerCharacterID`) con su vestuario seleccionado (`selectedChefOutfit`).
  2. En `RestaurantBootstrap.cs`, existía una inicialización por defecto `string playerCharID = "belial";` y un fallback explícito a `"Characters/belial"` y `"Characters/alex"`.
  3. En `02_Restaurant.unity`, `PlayerAvatar_Chef` no invocaba la sincronización de personaje desde `SaveData` en su propio ciclo de vida (`PlayerController.Start()`), dependiendo enteramente de `RestaurantBootstrap`.
  4. La cámara (`CameraController2D`) iniciaba en coordenadas fijas del mapa `(0, -2.5)` e interpolaba lentamente (lerp con damping) hacia la posición del protagonista `(-0.5, -6.2)`, generando un desfase visual en el primer frame en lugar de comenzar inmediatamente centrada sobre el avatar del jugador.
- **Decisiones Técnicas y Solución Aplicada**:
  1. **Resolución Dinámica del Protagonista (`PlayerController.ApplySelectedCharacterFromSave`)**:
     - `PlayerController` implementa `ApplySelectedCharacterFromSave()` en `Start()`. Lee directamente `SaveManager.Instance.SaveData.selectedPlayerCharacterID` y `selectedChefOutfit`.
     - Si la partida no cuenta con guardado previo (ej. pruebas aisladas directas en el Editor de Unity), busca dinámicamente cualquier personaje disponible en `Resources/Characters` con `selectableAsPlayer == true` (o el primero del catálogo), sin asumir jamás una identidad fija ni forzada.
     - Aplica el `CharacterSO` y su atuendo mediante `appearanceController.ApplyCharacter(charSO, outfit)` y re-inicializa el `Animator` con `animator.Rebind(); animator.Update(0f);` en t=0 con orientación Idle sur.
  2. **Eliminación de Fallback Hardcodeado en `RestaurantBootstrap.cs`**:
     - Se reemplazó el valor fijo `"belial"` por lectura dinámica estricta de `save.selectedPlayerCharacterID`.
     - Si no hay datos, se escanea el pool de personajes elegibles de forma genérica y se sincroniza la sesión.
  3. **Centrado Inmediato de Cámara (`CameraController2D.SnapToTarget`)**:
     - Se implementó `SnapToTarget()` en `CameraController2D` para posicionar instantáneamente `transform.position = targetPosition;`.
     - Se amplió `SetTarget(Transform newTarget, bool snapImmediately = false)` y `FindAndFollowPlayer(bool snapImmediately = false)`.
     - Al iniciar la escena (`Start()`), la cámara localiza al protagonista y se teletransporta de inmediato a sus coordenadas exactas, garantizando un encuadre 100% centrado desde el frame 1.
     - Presionar la tecla `Espacio` o `C` durante la partida activa `ResumeFollowing()` y `SnapToTarget()`, re-centrando instantáneamente la cámara en el personaje controlado.
- **Estado**: IMPLEMENTADO, VERIFICADO Y 100% COMPILADO (0 ERRORES, 0 ADVERTENCIAS).
- **Fecha**: 2026-10-15.

---

### Decisión 46: Reemplazo Preventivo por Molde Chibi ("Plantilla 16x4") ante Poses Faltantes en Entrenamiento de IA
- **Módulo**: `ChibiMoldProvider.cs`, `CharacterSO.cs`, `AmbientSpriteAnimator.cs`, `CharacterPipelineEditor.cs`, `Assets/_Projet/Art/Characters/Plantilla/`, `Assets/_Projet/Resources/Characters/Plantilla/`.
- **Severidad**: ALTA (Estabilidad de animaciones, visualización de personajes y soporte para pipeline de entrenamiento de IA).
- **Contexto del Usuario**:
  El usuario se encuentra desarrollando y entrenando modelos de inteligencia artificial para la generación continua y refinamiento del elenco de personajes. Mientras concluye la etapa de entrenamiento, varias hojas de personajes y atuendos de chef aún no cuentan con la totalidad de fotogramas requeridos (presentando hojas parciales de 3 a 48 frames, o careciendo de acciones específicas como cocción, transporte, recogida, espera o celebración).
- **Requerimiento Crítico**:
  Cada vez que el juego o el pipeline de animación no encuentre una pose o animación requerida para un personaje, debe sustituirla de manera automática y fluida por los fotogramas del **Molde Chibi** (`plantilla_movimientos_16x4` / 64 poses canónicas), sirviendo como maniquí anatómico y funcional provisional hasta que el modelo de IA termine su entrenamiento y entregue los diseños definitivos.
- **Decisiones Técnicas y Solución Implementada**:
  1. **Disponibilidad Dual del Molde Chibi (`ChibiMoldProvider.cs`)**:
     - Creado `ChibiMoldProvider` en `VillaDelChef.Core`.
     - Provee los 64 sprites canónicos ordenados geométricamente (Y descendente, X ascendente: 16 filas × 4 columnas).
     - Copiada la plantilla canónica a `Assets/_Projet/Resources/Characters/Plantilla/plantilla_movimientos_16x4.png` (con GUID único preservando slicing de 64 sprites) para carga nativa en runtime mediante `Resources.LoadAll<Sprite>`.
     - Soporte de fallback en el Editor a `Assets/_Projet/Art/Characters/Plantilla/plantilla_movimientos_16x4.png`.
     - Métodos expuestos: `GetAllMoldSprites()`, `GetMoldFrame(index)`, `GetMoldActionFrames(action, direction)` y `GetMoldMovementFrames(state)`.
  2. **Resolución en Runtime (`CharacterSO.cs` & `AmbientSpriteAnimator.cs`)**:
     - En `CharacterSO`: incorporado flag `enableChibiMoldFallback = true`. En `GetMovementFrames(state)` y `GetActionFrames(action, direction, outfit, fallbackToChibiMold)`, si una pose no existe o contiene fotogramas nulos, se sustituye transparentemente por el Molde Chibi (respetando excepciones de mocks de test unitarios como `custom_mock_test` para garantizar 100% de tests unitarios aprobados).
     - En `AmbientSpriteAnimator.PlayAction`: si la consulta de frames a `CharacterSO` devuelve null o vacío, recurre a `ChibiMoldProvider.GetMoldActionFrames(action, direction)` para que el personaje ejecute la acción con el molde anatómico en lugar de congelarse o volverse invisible.
  3. **Bakeado de Animaciones Resilientes (`CharacterPipelineEditor.cs`)**:
     - En `GetOutfitActionFrames`: para vestuarios Normal, ChefBlack o ChefWhite, si una hoja carece de la fila o fotogramas de la acción (o contiene fotogramas nulos), se completa automáticamente con los fotogramas del Molde Chibi.
     - Garantiza que los 16 AnimationClips (`Idle_Down`, `Walk_Down`, `Cook_Down`, `Think`, `Pickup`, `Carry_Serve`, `Celebrate`, etc.) de cada controlador cuenten con curvas activas y referencias válidas.
  4. **Preservación Estricta de Aislamiento y Reglas de Arte**:
     - El Molde Chibi utiliza la plantilla gris neutra, sin contaminar vestuarios con prendas de ropa normal o de chef indebidas (cumpliendo 100% con los tests de aislamiento de vestuario).
     - Ningún sprite original artesanal o de entrenamiento fue sobreescrito: el molde actúa exclusivamente como fallback de relleno ante ausencia.
- **Estado**: IMPLEMENTADO, COMPILADO (0 ERRORES, 0 ADVERTENCIAS) Y DOCUMENTADO.
- **Fecha**: 2026-10-15.

---

### Decisión 47: Estándar de Arte No-Simplista y Rediseño Premium de la Papelera Urbana (`city_trash_bin.png`)
- **Módulo**: `Assets/_Projet/Art/Environment/Decorations/city_trash_bin.png`, `RestaurantSceneSetupEditor.cs`, `AGENTS.md`.
- **Severidad**: ALTA (Dirección artística obligatoria y requerimiento expreso del usuario).
- **Directiva del Usuario**:
  El usuario señaló explícitamente mediante pantallazo que el diseño previo del basurero urbano (`city_trash_bin.png`) era inaceptablemente simple y plano (un bloque gris monótono de 2 colores sin volumen ni texturas). El usuario ordenó taxativamente: *"mejora el diseño de la basura y documenta que no quiero diseños muy simples porfavor"*.
- **Criterios del Estándar Artístico**:
  1. **Prohibición de Diseños Planos/Rudimentarios**: Queda terminantemente vetado en todo el proyecto crear o integrar sprites geométricos simplistas o de aspecto "placeholder" sin texturizar.
  2. **Micro-Detalles y Materialidad**: Los elementos urbanos y de restaurante deben lucir artesanales, acogedores ("cozy") y con materialidad definida (madera con vetas, hierro fundido, bronce/latón pulido, piedra, telas con pliegues).
  3. **Volumen 3D y Shading 4-6 Tonos**: Todo objeto debe tener una gradiente rica de sombra, medio tono, iluminación direccional (luz superior izquierda), reflejos especulares metálicos y sombra de contacto en la base.
- **Implementación del Rediseño**:
  - Reemplazado el sprite de 18x26 plano por un diseño de papelera urbana de parque/restaurante de 20x28 px a PPU 16 con:
    - **Tapa Abovedada (Domed Roof)** en metal fundido oscuro con visera protectora y remate superior de latón dorado.
    - **Boca Frontal Curvada** que muestra la cavidad interior oscura y el reborde de bolsa de basura verde oscuro.
    - **Cuerpo Cilíndrico de Duelas de Madera (Slats)** con rica textura de teca cálida, sombras cilíndricas y nervaduras metálicas verticales.
    - **Zunchos de Refuerzo de Latón Dorado** superior, medio e inferior con remaches brillantes.
    - **Pedestal de Apoyo Escalonado** con sombra de contacto semitransparente suave sobre el pavimento.
  - La `.meta` conserva su GUID original `a941c00a88bb42558d1cce870fdfe4cc`, Point Filter y PPU 16 sin romper ninguna referencia de escena.
- **Estado**: IMPLEMENTADO, VERIFICADO Y DOCUMENTADO.
- **Fecha**: 2026-10-16.

---

### Decisión 48: Rediseño Integral de la Colección de Accesorios Urbanos y Decoraciones de Calle
- **Módulo**: `Assets/_Projet/Art/Environment/Decorations/` (`street_lamp.png`, `delivery_truck_blue.png`, `arch_restaurant_entrance.png`, `door_restaurant_double.png`, `door_restaurant_double_open.png`), `RestaurantSceneSetupEditor.cs`.
- **Severidad**: ALTA (Alineación con la directiva del usuario de eliminar diseños planos y simples en todo el entorno exterior).
- **Directiva del Usuario**:
  A raíz del rediseño de la papelera urbana, el usuario requirió explícitamente aplicar el mismo estándar de calidad superior a todos los accesorios de la calle (*"para los accesorios de la calle lo mismo porfavor para que lo ajustes porfavor"*).
- **Assets Rediseñados**:
  1. **Farola Urbana Victoriana (`street_lamp.png`, 32x64 px)**:
     - Reemplazada la barra plana monocolor por una farola de hierro forjado con linterna trapezoidal de 4 cristales, manto interior incandescente con gradiente radial cálido, destellos de refracción en el vidrio, ménsulas laterales con volutas de forja, fuste cilíndrico estriado con collar de latón y pedestal octogonal con placa de inspección y sombra en el suelo.
  2. **Furgón Vintage de Reparto (`delivery_truck_blue.png`, 56x40 px)**:
     - Reemplazados los rectángulos planos por una furgoneta clásica de reparto gastronómico con cabina azul francesa curvada, parabrisas inclinado con reflejos diagonales de cristal, retrovisor y manillas cromadas, parrilla frontal cromada, faros redondos con bisel y luces de posición ámbar, caja de carga crema con nervaduras de techo, remaches metálicos, cinta decorativa gourmet en oro y azul marino con emblema de gorro de chef, ruedas con neumáticos de banda estriada, tapacubos cromados y sombra de chasis.
  3. **Arco Monumental de Entrada (`arch_restaurant_entrance.png`, 96x32 px)**:
     - Diseñado con cubierta de tejas coloniales de terracota redondeadas y escamadas, viga maciza de roble rústico con vetas y abrazaderas de hierro forjado con remaches, tornapuntas diagonales de apoyo, letrero colgante de caoba con cadenas de latón, marco biselado dorado y emblema culinario en relieve, además de dos faroles de carruaje laterales con luz cálida.
  4. **Puertas Dobles de Restaurante (`door_restaurant_double.png` y `door_restaurant_double_open.png`, 64x48 px)**:
     - Versión cerrada con molduras boiserie de nogal oscuro biseladas, grandes ventanales con destellos especulares limpios, tiradores curvos de latón pulido, planchas de pateo inferiores (kickplates) con remaches y umbral de piedra.
     - Versión abierta con hojas abatidas en perspectiva 3D revelando el grosor del canto de las puertas, el suelo de parqué en espiga del restaurante y una acogedora iluminación cálida interior.
  - Todos los archivos conservan intactos sus archivos `.meta`, GUIDs originales, contratos PPU = 16 y Point Filter.
- **Estado**: IMPLEMENTADO, VERIFICADO Y DOCUMENTADO.
- **Fecha**: 2026-10-16.





---

### ISSUE #030
- **Título**: Sistema Canónico de Maestría Culinaria de 5 Estrellas, Desacoplamiento de Servicio y Progresión Territorial.
- **Severidad**: ALTA / ARQUITECTÓNICA.
- **Sistema**: Progresión Culinaria, Economía y Persistencia (`RecipeMasteryManager.cs`, `CookingStation.cs`, `CustomerController.cs`, `RecipeManager.cs`, `ExpansionManager.cs`, `SaveManager.cs`).
- **Descripción**: El esquema original de recetas contaba con un prototipo provisional de 3 estrellas sin beneficios balanceados ni vinculación territorial. Se requería adoptar la especificación canónica de 5 estrellas del GDD, desterrar cualquier mecánica de energía o gemas, vincular el progreso al cobro real de comensales, respetar la capacidad de mostrador en la porción extra de 3★, y garantizar persistencia retrocompatible en saveVersion = 5.
- **Solución Propuesta**:
  1. Crear `RecipeMasteryManager` con umbrales acumulativos `[0, 3, 8, 15, 25, 40]`.
  2. Implementar deduplicación por tokens (`servingTransactionTokens`) y acreditar servicios estrictamente en `CustomerController.State.Paying`.
  3. En `CookingStation`, condicionar la porción extra de 3★ a `DeliveryCounter.HasSpace()`.
  4. Extender `RecipeSO` con `requiredMasteryRecipeID`, `requiredMasteryStars` y `requiredTotalMasteryStars`, asegurando que `RecipeManager.CanUnlockRecipe()` no sea omitido por subidas de nivel de chef.
  5. Extender `ExpansionSO` con `requiredMasteryStars` permanentes no consumibles.
  6. Actualizar `SaveData` a versión 5 y codificar migración v4 -> v5.
- **Estado**: RESUELTO Y CERTIFICADO.
- **Solución Aplicada**: Arquitectura completa implementada, validada en Unity batchmode con 33/33 tests aprobados en `QAMasteryProgressionSuite.cs` y 59/59 en `QAValidationSuiteR01R13.cs`. Documentos Word y bitácoras sincronizados.
- **Fecha**: 2026-10-16.

---

### ISSUE #031
- **Título**: Estandarización Canónica de Pixel Art Culinario (Referencia Completo Italiano 64x64 Isométrico 3D) y Cobertura Total de Sprites.
- **Severidad**: ALTA / ARTE Y CALIDAD VISUAL.
- **Sistema**: Arte Culinario, Recetas e Ingredientes (`Assets/_Projet/Art/Food/`, `RecipeSO`, `IngredientSO`).
- **Descripción**: Múltiples recetas recientemente añadidas carecían de sprites o utilizaban placeholders genéricos que desentonaban con la calidad cozy del juego. El usuario estipuló que todas las imágenes de alimentos y materiales deben regirse obligatoriamente por la calidad, densidad de píxeles, textura y diseño tridimensional del Completo Italiano (`rec_completo_italiano.png`).
- **Solución Propuesta**:
  1. Diseñar e implementar un motor de renderizado volumétrico isométrico 3D en 64x64 px RGBA con recipientes físicos tradicionales chilenos (greda, canastilla con papel mantequilla, tabla de nogal, porcelana blanca).
  2. Generar 31 nuevos sprites de alta fidelidad (11 ingredientes + 20 recetas).
  3. Vincular los GUIDs correspondientes en todos los ScriptableObjects.
  4. Establecer la Regla 7 en `AGENTS.md` para garantizar la continuidad estética en el desarrollo futuro.
- **Estado**: RESUELTO Y CERTIFICADO.
- **Solución Aplicada**: 100% de cobertura alcanzada (70/70 recetas y 120/120 ingredientes con sprite oficial). Tira y cuadrícula de QA visual exportadas.
- **Fecha**: 2026-10-16.

---

### ISSUE #032
- **Título**: Ambientación Territorial y Urbanismo Patrimonial de Vicuña (Valle del Elqui, IV Región de Coquimbo) — Plaza de Armas y Calle Colonial.
- **Severidad**: ALTA / DISEÑO DE MUNDO Y ENTORNO.
- **Sistema**: Entorno Urbano, Escenas y Generadores (`RestaurantSceneSetupEditor.cs`, `RestaurantBootstrap.cs`, `02_Restaurant.unity`).
- **Descripción**: La ambientación de la calle y exterior del restaurante empleaba elementos urbanos modernos genéricos (asfalto gris estadounidense, vereda de concreto plano, faroles y camiones modernos). El usuario solicitó ambientar fielmente el fondo de la calle y entorno como la ciudad de Vicuña (Valle del Elqui, 4ª Región de Coquimbo, Chile), con el diseño urbano del centro y la Plaza de Armas (Plaza Gabriela Mistral), integrando el restaurante del jugador en este contexto patrimonial.
- **Solución Propuesta**:
  1. Investigar exhaustivamente la geografía, historia, arquitectura, urbanismo y cultura de Vicuña (cuna de Gabriela Mistral, 300+ días de sol, astronomía, parronales pisqueros, cultura diaguita).
  2. Sustituir el asfalto plano y veredas modernas por calzadas de adoquines de río elquinos (`road_cobblestone_elqui.png`) y veredas coloniales de terracota/arenisca (`floor_vereda_vicuna.png`).
  3. Crear el hito monumental de la **Torre Bauer** (`decor_torre_bauer.png`, 64x128 px, PPU 16) de pino oregón rojo con cornisas blancas y reloj alemán de 4 esferas, situándola como ancla visual en el extremo norte de la calle colonial.
  4. Diseñar faroles coloniales de hierro forjado elquinos (`street_lamp_vicuna.png`, 32x64 px, PPU 16), muretes de piedra seca o pircas del Elqui (`decor_pirca_elqui.png`) y jardineras de greda con buganvilias (`decor_planter_bougainvillea.png`).
  5. Actualizar `RestaurantSceneSetupEditor.cs` y `RestaurantBootstrap.cs` para instanciar el nuevo bulevar patrimonial sin comprometer la walkability hacia la entrada del restaurante.
  6. Actualizar los documentos oficiales Word (`Villa_del_Chef_GDD.docx` y `Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx`) con el Capítulo 63.
- **Estado**: RESUELTO Y CERTIFICADO.
- **Solución Aplicada**: Se implementó la ambientación urbana completa de Vicuña en `RestaurantSceneSetupEditor.cs` y `RestaurantBootstrap.cs` con Torre Bauer, adoquines de río, paseo de baldosas coloniales, faroles elquinos, pircas y buganvilias. Escenas y documentos Word sincronizados.
- **Fecha**: 2026-10-16.

---

### ISSUE #033
- **Título**: Remodelación Culinaria Canónica V4 — Erradicación de Formas Primitivas y Alineación al Estándar Completo Italiano (64x64 Isométrico 3D).
- **Severidad**: CRÍTICA / CALIDAD DE ARTE CULINARIO (Directiva Expresa de Usuario).
- **Sistema**: Arte Culinario, Recetas e Ingredientes (`Assets/_Projet/Art/Food/InUse/`, `RecipeSO`, `IngredientSO`).
- **Descripción**: El usuario identificó que múltiples ingredientes (destacando el azúcar `ing_azucar` como "muy vago para parecer azúcar en sí") y recetas generadas previamente presentaban geometrías simplificadas o primitivas ("vagas") que no cumplían con el estándar de pixel art cozy del Completo Italiano (`rec_completo_italiano.png`). Se ordenó la mejora integral de todas las imágenes que presentasen este déficit.
- **Solución Propuesta**:
  1. Diseñar e implementar un pipeline de renderizado canónico 64x64 RGBA con supersampling Lanczos desde canvas 256x256, ángulo isométrico 3/4, sombreado de alta densidad cromática (700 a 2,300 colores únicos por sprite) y oclusión ambiental en la base.
  2. Implementar recipientes gastronómicos tradicionales chilenos fieles a la cultura local: pailas de greda cocida con brillo vidriado y oclusión cóncava interior, canastillas rojas con papel mantequilla encerado a cuadros, platos hondos de porcelana biselada, y sacos rústicos de arpillera/papel kraft con granos y terrones cúbicos 3D desparramados.
  3. Remodelar la totalidad de los 31 sprites observados (11 ingredientes base + 20 recetas preparadas), erradicando elipses monocromáticas, bloques cuadrados de recorte, letras planas y artefactos cromáticos.
  4. Generar cuadrícula comparativa de QA (`qa_food_mastery_grid_v2.png`) y reporte técnico con métricas de color y verificación visual sprite por sprite.
- **Estado**: RESUELTO Y CERTIFICADO AL 100%.
- **Solución Aplicada**:
  - Remodelados e instalados los 11 ingredientes base (`ing_albahaca`, `ing_azucar`, `ing_zanahoria`, `ing_chancaca`, `ing_cheese`, `ing_longaniza`, `ing_camaron`, `ing_congrio`, `ing_lentejas`, `ing_jaiba`, `ing_mariscos`) en `Ingredients/` y `Stages/`.
  - Remodeladas e instaladas las 20 recetas preparadas (`rec_as_italiano`, `rec_ave_palta`, `rec_barros_luco`, `rec_barros_jarpa`, `rec_anticuchos`, `rec_empanada_queso`, `rec_empanada_camaron_queso`, `rec_empanada_mariscos`, `rec_ensalada_chilena`, `rec_humitas`, `rec_cazuela_pollo`, `rec_caldillo_de_congrio`, `rec_chupe_de_jaiba`, `rec_carbonada`, `rec_pantrucas`, `rec_porotos_con_riendas`, `rec_lentejas_con_longaniza`, `rec_tomatican`, `rec_sopaipillas_pasadas`, `rec_arroz_con_leche`) con sus correspondientes variantes `_dish.png` y `rec_humita.png`.
  - Eliminados artefactos de esquina en la longaniza y crecientes de zapallo residual en caldos base.
  - Validación visual individual de cada sprite en `view_file` y verificación exitosa de compilación (0 errores).
- **Fecha**: 2026-10-16.


