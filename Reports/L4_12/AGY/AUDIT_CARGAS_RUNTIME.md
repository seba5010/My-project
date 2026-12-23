# AUDIT_CARGAS_RUNTIME — Villa del Chef (Android Modesto)

**Alcance**: `Assets/_Projet/Scripts` (excluyendo `Core/Editor` y carpetas `Editor`), analizado de forma estática sin modificar código ni ejecutar Unity.  
**Prioridad**: De mayor a menor impacto en frame-time, picos de GC y memoria nativa (VRAM/RAM) durante el gameplay del restaurante en dispositivos Android modestos.

---

## 1. Prioridad Crítica — Por frame / Corrutinas en bucle / Cada cliente o pedido

### 1.1 Escaneos de escena (`FindObjectsByType` / `FindAnyObjectByType`) por cliente o bucle
- **`Assets/_Projet/Scripts/Customers/CustomerController.cs:3023-3025`** (`IgnoreStaffCollisions`, invocado desde `RefreshStaffCollisions()`, spawn en línea `2996`, `LeaveRestaurantRoutine` en línea `2782` y evento `WorkerManager.OnWorkersChanged`)
  - **Frecuencia**: Por cada cliente que entra, por cada cliente que sale y cada vez que cambia la lista de trabajadores.
  - **Costo estimado**: Alto en CPU/frame (recorre todos los `PlayerController` y `WorkerController` activos de la escena + `GetComponentsInChildren<Collider2D>()` por cada cliente).
  - **Arreglo mínimo**: Usar `PlayerController.Instance` y una lista estática `WorkerController.ActiveWorkers` (o `KitchenActor.ActiveActors`) en lugar de `FindObjectsByType`.

- **`Assets/_Projet/Scripts/Workers/WorkerController.cs:1380`** (`NotifyPlayerAttending`)
  - **Frecuencia**: Cada vez que el jugador interactúa manualmente con un cliente o mesa.
  - **Costo estimado**: Medio-Alto (escaneo completo de `WorkerController` en escena en el frame de interacción).
  - **Arreglo mínimo**: Mantener `private static readonly List<WorkerController> ActiveWorkers` (registro en `OnEnable`/`OnDisable`) e iterar esa lista.

- **`Assets/_Projet/Scripts/Narrative/V8/V8ConversationCoordinator.cs:805, 811`** (`AmbientLoop` / `TryStartAmbientConversation`)
  - **Frecuencia**: Corrutina en bucle infinito (`while (true)`) cada 18–28 s.
  - **Costo estimado**: Alto cuando dispara (escanea toda la escena buscando `VicunaPedestrianSpawner` y todos los `PedestrianWalker` activos).
  - **Arreglo mínimo**: Cachear la referencia a `VicunaPedestrianSpawner` y usar un registro estático de `PedestrianWalker` activos.

---

### 1.2 `Resources.Load` / `Resources.LoadAll` por cliente, estación o interacción
- **`Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:98, 106, 118, 128, 178, 381, 422, 425`** (`Operations()`, `AppendPreparationOperations()`, `TakeDish()`)
  - **Frecuencia**: Cada vez que el jugador o ayudante consulta/abre las operaciones de un electrodoméstico (`Operations()`).
  - **Costo estimado**: Muy Alto (dispara `Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes")`, `Resources.LoadAll<IngredientSO>("Ingredients")`, `Resources.LoadAll<RecipeSO>("Recipes")` + múltiples `Resources.Load` dentro de `foreach`, generando I/O, deserialización y picos de GC en Android).
  - **Arreglo mínimo**: Cachear `CraftingRecipeSO[]`, `IngredientSO[]` y `RecipeSO[]` en diccionarios estáticos por ID (lazy-init una sola vez por sesión).

- **`Assets/_Projet/Scripts/Customers/CustomerController.cs:516, 519, 571, 590`** (`EnsureOrderBubbleVisual()`, llamado en `Setup` de cada cliente)
  - **Frecuencia**: Por cada cliente nuevo instanciado (y en cada fallback sin pool).
  - **Costo estimado**: Medio-Alto (4 `Resources.Load<Sprite>` para burbuja y barra de paciencia + búsqueda/creación de 6 `GameObject` hijos).
  - **Arreglo mínimo**: Cachear los 4 `Sprite` en campos `static` de `CustomerController` y asegurar que `CustomerManager` precaliente `ObjectPoolManager` con `customerPrefab`.

- **`Assets/_Projet/Scripts/Workers/WorkerProductionPlanner.cs:101`** (`TryDispatchColdStorageFetch`)
  - **Frecuencia**: Cada vez que un ayudante va a buscar un ingrediente al frío.
  - **Costo estimado**: Medio (`Resources.Load<IngredientSO>` repetido pese a que la clase ya tiene `GetAllIngredients()` cacheado en línea `391`).
  - **Arreglo mínimo**: Construir un `Dictionary<string, IngredientSO>` a partir de `cachedIngredients` en `GetAllIngredients()`.

- **`Assets/_Projet/Scripts/UI/CookStationUI.cs:345, 561, 930`** (`OpenForAppliance`, `UpdatePortrait`, `BuildMobileRecipes`)
  - **Frecuencia**: Cada vez que se abre el panel de cocina/electrodoméstico (y en `BuildMobileRecipes` dentro del `for` de recetas).
  - **Costo estimado**: Medio (`Resources.Load<RecipeSO>` en bucle, `Resources.Load<CharacterSO>` al abrir, `Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice")` en cada tile).
  - **Arreglo mínimo**: Cachear el sprite primario de botón en un campo de instancia (como ya hace con `mobileCardSprite` en línea `789`) y usar diccionario estático para `RecipeSO` / `CharacterSO`.

---

### 1.3 `new GameObject` / `Instantiate` y `Destroy` frecuentes sin pooling (platos, burbujas, herramientas, tarjetas)
- **Ciclo de vida completo de platos (`DishInstance`) y fase de cocción**:
  - Creación: `Assets/_Projet/Scripts/Cooking/CookingStation.cs:419, 436, 459` (`RestoreReadyDish`, `FinishCooking`, `SpawnCookingPhaseVisual`), `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:378, 397` (`TakeDish`, `ShowOutput`).
  - Destrucción: `Assets/_Projet/Scripts/Cooking/CookingStation.cs:192`, `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:556`, `Assets/_Projet/Scripts/Workers/WorkerController.cs:291`, `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:334, 423`, `Assets/_Projet/Scripts/Restaurant/Table.cs:1629, 1780, 1790`, `Assets/_Projet/Scripts/Customers/CustomerController.cs:1264, 2818`.
  - Vapor por plato: `Assets/_Projet/Scripts/Cooking/FoodMotionAnimator.cs:401, 476` (`InitSteamPuffs` crea `steamPuffCount` `GameObject`s + `AddComponent<SpriteRenderer>()` por plato y `ClearSteamPuffs` los destruye).
  - **Frecuencia**: Por cada plato cocinado, servido, comido o descartado.
  - **Costo estimado**: Alto (fragmentación de heap, `AddComponent` en caliente y picos de GC al destruir jerarquías con `FoodMotionAnimator` y puffs).
  - **Arreglo mínimo**: Registrar un prefab base de `DishInstance` (con `SpriteRenderer` y `SteamPuff` hijos ya pre-creados) en `ObjectPoolManager` y reciclarlo al terminar de comer/descartar.

- **`Assets/_Projet/Scripts/Cooking/KitchenActor.cs:514, 529, 532, 643, 652`** (`ShowIngredientCarry`, `ShowTool`, `FinishTask`)
  - **Frecuencia**: Por cada recogida de ingrediente o paso de preparación con herramienta.
  - **Costo estimado**: Medio (`new GameObject` + `AddComponent<SpriteRenderer>()` + `Destroy` en cada tarea).
  - **Arreglo mínimo**: Mantener un `SpriteRenderer` hijo reutilizable para `ingredientCarryVisual` y otro para `toolVisual`, alternando `enabled` y `sprite`.

- **`Assets/_Projet/Scripts/Customers/CustomerController.cs:2559`** (`ShowNarrativeDialogue`)
  - **Frecuencia**: Por cada diálogo narrativo sobre un cliente.
  - **Costo estimado**: Medio (`new GameObject("NarrativeDialogueText")` + `AddComponent<TextMesh>()` + `Resources.GetBuiltinResource<Font>`).
  - **Arreglo mínimo**: Cachear el `TextMesh` y la fuente tras la primera creación y reutilizarlo.

- **Nota positiva verificada**: `FloatingTextManager.cs:181-205` ya implementa pooling (`ObjectPoolManager` + `localPool`) y `CustomerController.DespawnCustomer():2870-2879` ya retorna a `ObjectPoolManager` cuando existe.

---

### 1.4 Concatenación de strings en `Update` / `LateUpdate` / `OnGUI` / Corrutinas
- **`Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterSpawner.cs:506-508, 522`** (`OnGUI`) y **`Assets/_Projet/Scripts/Urban/VicunaDocumentationMap.cs:201, 209, 214`** (`OnGUI`)
  - **Frecuencia**: Múltiples veces por frame (Layout + Repaint + Input) mientras estén activos.
  - **Costo estimado**: Alto en GC si quedan activos en build Android.
  - **Arreglo mínimo**: Envolver bloques `OnGUI` de diagnóstico con `#if UNITY_EDITOR || DEVELOPMENT_BUILD` o cachear los textos.

- **`Assets/_Projet/Scripts/UI/KitchenStationView.cs:258, 269, 297, 307`** (`LateUpdate`) y **`Assets/_Projet/Scripts/UI/CookStationUI.cs:457, 471`** (`Update` / `LateUpdate`)
  - **Frecuencia**: En `KitchenStationView` ya están protegidos por comparación de clave/segundo (solo asignan al cambiar de paso o segundo); en `CookStationUI:471` (`"Recipe_" + selectedRecipe.recipeID`) solo corre cuando `navigationDirty == true`.
  - **Costo estimado**: Bajo (mitigado por caché de estado), pero `CookStationUI:471` puede cachear el nombre del botón en `selectedRecipe` si se abre mucho en móvil.

- **`Assets/_Projet/Scripts/UI/VendorUI.cs:470, 477`** (`Update`)
  - **Frecuencia**: 1 vez por segundo (`timerTick >= 1f`) mientras la tienda está abierta.
  - **Costo estimado**: Bajo (1 asignación/s).
  - **Arreglo mínimo**: Usar `StringBuilder` reutilizable si se requiere cero GC.

- **Nota verificada**: `CustomerPatienceCountdownUI.Refresh()` (`CustomerController.cs:393-399`) ya está limitado a 1 llamada por segundo entero por cliente.

---

## 2. Prioridad Media — Al abrir paneles UI frecuentes y memoria de texturas

- **`Assets/_Projet/Scripts/UI/OrderBoardUI.cs:415-425, 462`** (`RefreshOrders` / `CreateOrderCard`)
  - **Frecuencia**: Cada vez que se abre o actualiza la pizarra de comandas.
  - **Costo estimado**: Medio-Alto (destruye todas las tarjetas previas con `Destroy` e instancia `orderCardPrefab` desde cero).
  - **Arreglo mínimo**: Reutilizar una `List<OrderCardUI>` como pool local (`SetActive(false)` a las sobrantes).

- **`Assets/_Projet/Scripts/UI/InventoryUI.cs:415-425, 433`** (`RefreshInventory`)
  - **Frecuencia**: Cada vez que se abre el inventario o se cambia de pestaña.
  - **Costo estimado**: Medio-Alto (`Destroy` de todas las tarjetas + `Resources.LoadAll<IngredientSO>("Ingredients")`).
  - **Arreglo mínimo**: Cachear `IngredientSO[]` en campo estático y reutilizar las tarjetas UI en lugar de destruirlas.

- **`Assets/_Projet/Scripts/UI/AlbumUI.cs:322, 361-368, 733`** (`new Texture2D` / `Sprite.Create` sin `Destroy`)
  - **Frecuencia**: Al cargar miniaturas de postales del álbum o crear placeholders.
  - **Costo estimado**: Alto en VRAM/RAM nativa en Android (cada `Texture2D` y `Sprite` creado dinámicamente queda sin liberar al cerrar o refrescar el álbum).
  - **Arreglo mínimo**: Cachear el sprite placeholder en un campo `static` y registrar los `Texture2D`/`Sprite` descargados para destruirlos en `OnDestroy()` o al reemplazar el `Image.sprite`.

- **`Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs:367`** (`Sprite.Create`)
  - **Frecuencia**: Al presentar `kitchen_worktop_der` (una vez por mueble si `part == null`).
  - **Costo estimado**: Bajo-Medio (2 `Sprite` con `HideFlags.DontSave` que no se destruyen en `OnDestroy`).
  - **Arreglo mínimo**: Cachear los 2 `Sprite` en campos `static` por textura fuente o destruirlos en `OnDestroy`.
