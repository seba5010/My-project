# QA_PEDIDOS_COCINABLES (L4_12 / AGY)

## Alcance
- Solo código de runtime/pruebas EditMode relacionado con selección de pedidos de clientes y el bloqueo por estación faltante.
- No se ejecutó Unity (según instrucción). No se tocaron SaveData, fórmulas de precios/tiempos, escenas, arte, QuestSO original, BuildManager, SaveManager, AudioManager, PauseMenuUI, EscapeRouter, RecipeMasteryManager ni `Assets/_Projet/Scripts/UI`.
- No se hizo `git add/commit/push/reset/checkout/clean/stash`.

## Verificación de hallazgos (código)

### 1) Selección de pedido y filtro de recetas cocinables
- `CustomerController.SelectDishFromMenu()` (`Assets/_Projet/Scripts/Customers/CustomerController.cs`) elige candidatos en este orden: platos listos en mostrador, recetas con ingredientes en inventario, preferencias del cliente y fallback. En todos los casos usa `RecipeManager.IsRecipeOrderable()` / `GetAvailableMenuRecipes()` / `ChooseOrderRecipe()`.
- `CustomerController.DecideOrderAndEat()` valida la receta final con `RecipeManager.IsRecipeOrderable()`. Si no es ordenable (ej. estación faltante), intenta reemplazarla por `GetRandomUnlockedRecipe()` y si no hay alternativa el cliente se retira (`LeaveRestaurantRoutine`), evitando quedar esperando un pedido imposible.
- Los pedidos forzados por episodio (`StoryEpisodeService`) también pasan por la misma validación posterior; si la receta de episodio no es cocinable se reemplaza por una ordenable.

### 2) Estación inexistente / no comprada / no activa
- `RecipeManager.IsRecipeOrderable()` rechaza recetas ocultas, no desbloqueadas, sin estación disponible o con ingredientes no obtenibles (`Assets/_Projet/Scripts/Managers/RecipeManager.cs`).
- `RecipeManager.HasAvailableStationFor()` solo acepta estaciones de cocina activas (`CookingStation.allActiveStations`, `isActiveAndEnabled`, `!AwaitingSurface`) y, cuando aplica, electrodomésticos/appliances de craft activos. No considera estaciones compradas pero no colocadas ni inactivas.
- Compatibilidad existente confirmada: `ProductionProfiles.CanCook()` permite que `HornoIndustrial` cocine recetas con `requiredStation == Horno` (`Assets/_Projet/Scripts/Cooking/ProductionContracts.cs`). Esto significa que recetas de tipo horno son cocinables si el horno industrial está activo; no se cambia esta regla.

### 3) Horno a leña (`station_horno`) y cocina inicial
- Confirmado en código/editor de layout: el starter incluye `station_horno_industrial` y **no** incluye `station_horno` (`Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs`, `RestaurantSceneSetupEditor`/BuildManager usan `station_horno_industrial`).
- `BuildManager.CanPurchaseFurniture()` bloquea `station_horno` y `station_horno_stone` hasta desbloquear `exp_crops` (`Assets/_Projet/Scripts/Building/BuildManager.cs`), coherente con la regla de negocio indicada.
- Resultado práctico: una receta que requiera una estación no activa/no comprada queda fuera por `HasAvailableStationFor()`. Las recetas de `StationType.Horno` siguen siendo cocinables si hay horno industrial (compatibilidad existente), lo cual es coherente porque la estación requerida sí es cocinable en cocina.

### 4) Ingredientes agotados con pedidos pendientes
- La selección de pedidos usa `IsRecipeOrderable()`: solo permite recetas con ingredientes obtenibles (comprables, en inventario o producibles en cadena con estación activa). Evita pedir recetas imposibles de conseguir.
- Si el pedido ya fue tomado y luego faltan ingredientes/estación, el cliente **no espera infinito**: `CustomerController.WaitEatPayAndLeave()` reduce paciencia cada frame y al agotarse ejecuta salida con penalización/reputación (`Paciencia agotada`), libera reservas y dispara `OnCustomerServed(false)`.
- No hay cuelgue de estación por falta de ingredientes al iniciar: `CookingStation.CanCook()` exige `InventoryManager.HasIngredients()`. Si faltan, no inicia.
- No hay cuelgue por cambio de stock durante preparación: `CookingStation.CommitCooking()` revalida y falla sin consumo parcial si ya no hay insumos; `KitchenActor.FinishTask()` libera la estación (`station.ReleaseTask(this)`) en el `finally` de la rutina. Esto evita estación atorada en preparación.

## Bug claro corregido (mínimo)
- **Aviso claro cuando falta insumo/estación para una comanda pendiente**: en `CustomerController.WaitEatPayAndLeave()` se agregó un aviso flotante no intrusivo (cooldown de 12s) cuando un comensal está esperando comida y su receta deja de ser ordenable (`RecipeManager.IsRecipeOrderable == false`). Mensaje: `Faltan ingredientes o estación para {receta}`. No cambia paciencia, precios, tiempos ni fórmulas; solo da feedback.
- También se resetea el cooldown del aviso al devolver el cliente al pool (`OnReturnToPool`) para no arrastrar estado entre reutilizaciones.

Archivo editado:
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`

## Pruebas EditMode agregadas
- `Assets/_Projet/Scripts/Core/Editor/QA_PedidosCocinablesEditModeTests.cs` (`Category("QA_PEDIDOS_COCINABLES")`)
  - `Recipe_NotOrderable_WhenRequiredStationMissing`: receta no ordenable sin estación activa y ordenable al activar estación.
  - `HornoRecipe_Orderable_WithIndustrialOven_AndNotWithoutAnyOven`: receta de horno bloqueada sin horno activo; permitida con horno industrial (compatibilidad canónica).
  - `WoodOvenStation_NotRequired_WhenIndustrialOvenExists_ButMissingStationBlocksOrder`: no pide receta de freidora si solo existe horno industrial.
  - `RandomUnlockedRecipe_NeverReturnsRecipeWithoutStation`: selección aleatoria nunca devuelve receta sin estación activa.
  - `Recipe_NotOrderable_WhenIngredientsNotObtainable`: bloquea receta sin insumos obtenibles y la permite cuando hay stock.
  - `CustomerPatience_Expires_AndDoesNotWaitForever_WhenOrderPending`: contrato de agotamiento de paciencia usado por la espera (no infinito).

## Pendientes / no tocados por alcance
- No se pudo ejecutar Unity/EditMode tests en este entorno (instrucción del usuario). Las pruebas quedaron listas para ejecución por Claude.
- No se revisó visualmente la escena `02_Restaurant.unity` (binaria; además fuera de alcance tocar escena). La verificación de estaciones iniciales se hizo por código (`KitchenLayoutPlan`/setup/editor).
- No se cambió `WorkerController`/UI; si se quisiera feedback adicional en tablero/UI de pedidos, sería un cambio fuera de los archivos mínimos de esta tarea.
