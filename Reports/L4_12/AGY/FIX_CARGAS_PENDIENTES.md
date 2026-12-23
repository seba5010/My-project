# FIX_CARGAS_PENDIENTES

**Ámbito**: pendientes de `Reports/L4_12/AGY/FIX_CARGAS_RUNTIME.md` y `Reports/L4_12/AGY/REV_CRUZADO_CARGAS.md` (escaneos de escena / `Resources.Load` por cliente o ciclo).  
**Regla aplicada**: cambios mínimos; solo 3 scripts listados; sin ejecutar Unity; sin cambios de firmas; sin `GetInstanceID`; sin tocar arte/escenas/`SaveData`/fórmulas/QuestSO/pool de textos flotantes/Phone/música.

## 1. Hallazgos verificados y cambios

### 1.1 `Assets/_Projet/Scripts/Customers/CustomerController.cs`

- **`EnsureOrderBubbleVisual` (líneas ~516, 521, 573, 592) — verificado, real**: cargaba 4 sprites UI con `Resources.Load<Sprite>` al construir la burbuja de cada cliente.
  - **Cambio**: cache estático por ruta (`cachedOrderBubbleSprite`, `cachedOrderBubbleFallbackSprite`, `cachedPatienceBgSprite`, `cachedPatienceFillSprite`) con helper `LoadUiSpriteCached(ref Sprite cache, string path)`.
  - **Seguridad**: si el asset queda destruido/descargado, la comparación `== null` de Unity fuerza recarga; si `Resources.Load` devuelve `null`, el helper no “pega” un valor válido y reintenta igual que antes. No retiene objetos de escena (son sprites de `Resources`). Misma ruta y mismo fallback (`bubble_thought_customer` -> `ui_chat_bubble_in_9slice`).

- **`IgnoreStaffCollisions` (líneas ~3028-3031) — verificado, real**: hacía `FindObjectsByType<PlayerController>` y `FindObjectsByType<WorkerController>` por cliente (llamado desde `EnsureNavigationPhysics` y `RefreshStaffCollisions`).
  - **Cambio**: usa `PlayerController.Instance` y el registro `WorkerManager.Instance.activeWorkers`.
  - **Seguridad**: no guarda referencias; lee singletons/lista en el momento de la llamada. Si un objeto fue destruido, `IgnoreAgainst`/la comparación `!= null` lo ignoran. Detecta trabajadores creados después porque `RefreshStaffCollisions` ya está suscrito a `WorkerManager.OnWorkersChanged` y el alta de workers actualiza `activeWorkers`; llamadas directas leen el estado actual de la lista. No retiene objetos de otra escena (no hay cache estático, solo lectura puntual).

No se cambió ninguna firma. Se releyó el archivo antes de cada edición por posible edición paralela de Codex.

### 1.2 `Assets/_Projet/Scripts/Workers/WorkerController.cs`

- **`NotifyPlayerAttending` (línea ~1380) — verificado, real**: hacía `FindObjectsByType<WorkerController>()` cada vez que el jugador atendía un cliente/mesa.
  - **Cambio**: ruta principal usa `WorkerManager.Instance.activeWorkers` (registro existente). Solo si no hay `WorkerManager`/lista (contexto defensivo, p. ej. prueba aislada) usa fallback de escaneo.
  - **Seguridad**: itera la lista actual (detecta workers creados después porque `WorkerManager` los registra). Ignora entradas nulas/inactivas. No retiene referencias entre escenas. No cambia la firma ni el comportamiento visible.

No se detectaron otros `FindObjectsByType/FindAnyObjectByType/Resources.Load` ejecutables en este archivo (solo un comentario histórico en línea ~1435).

### 1.3 `Assets/_Projet/Scripts/Workers/WorkerProductionPlanner.cs`

- **`TryDispatchColdStorageFetch` (línea ~101) — verificado, real**: hacía `Resources.Load<IngredientSO>("Ingredients/" + ingredientId)` pese a existir `cachedIngredients`/`GetAllIngredients()`.
  - **Cambio**: nuevo `cachedIngredientsById` (`Dictionary<string, IngredientSO>`) y helper `GetIngredientById(string ingredientId)`. `TryDispatchColdStorageFetch` usa `GetIngredientById`.
  - **Seguridad**: el diccionario se construye perezosamente desde `GetAllIngredients()` (cache existente). Si la entrada cacheada fue destruida/descargada (`cached == null`), hace fallback puntual a `Resources.Load` y refresca/elimina la entrada. Si un ID no estaba en el cache, también hace fallback puntual (cubre casos no presentes en el array). `ResetStatics()` limpia `cachedIngredientsById` para no retener estado entre cargas de dominio. No retiene objetos de escena (ScriptableObjects de `Resources`). No cambia firma ni resultado visible.

## 2. Hallazgos revisados sin cambio

| Hallazgo | Verificación | Decisión |
|---|---|---|
| `CustomerController` otros `FindObjectsByType/Resources.Load` | Grep solo mostró los 4 `Resources.Load<Sprite>` de burbuja y los 2 `FindObjectsByType` de `IgnoreStaffCollisions`. | No había otros casos en este archivo. |
| `WorkerController` otros escaneos/cargas | Grep mostró solo `NotifyPlayerAttending` como escaneo real; línea 1435 es comentario. | Sin cambio adicional. |
| `WorkerProductionPlanner` `Resources.LoadAll` | `GetAllIngredients()` / `GetCraftRecipes()` ya cachean por carga única (`cachedIngredients`/`cachedCrafts`) y `ResetStatics()` los limpia. | Ya mitigado; no se cambió. |

## 3. Pendientes (fuera de los 3 archivos permitidos)

No editados por alcance de esta tarea (reservados a otros agentes/archivos):
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` (98,106,118,128,178,381,422,425): `Resources.LoadAll`/`Resources.Load` en `Operations()`.
- `Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterSpawner.cs`: debug `OnGUI`.
- `Assets/_Projet/Scripts/Narrative/V8/V8ConversationCoordinator.cs` (si aplica al backlog original): escaneo de `PedestrianWalker[]` pendiente según FIX previo.
- Pooling estructural 1.3 (`DishInstance`, burbujas, `KitchenActor.ShowIngredientCarry/ShowTool`, vapor de `FoodMotionAnimator`) y registro estático de walkers en `VicunaPedestrianSpawner.cs`.

## 4. Compilación / pruebas

- **No se ejecutó Unity** (lo corre el usuario/Claude después).
- Prueba indicada: `Assets/_Projet/Scripts/Core/Editor/FixCargasPendientesEditModeTests.cs`. **No existe en el workspace al momento de esta tarea** (verificado por lectura); no se creó ni se ejecutó.
- Revisión local de seguridad de compilación: sin cambios de firmas, sin `GetInstanceID`, sin miembros `internal/private` nuevos expuestos a tests, variables declaradas, `using` necesarios ya presentes (`System.Collections.Generic`/`System` donde aplica).
- Grep en `Assets/_Projet/Scripts/Core/Editor/`: no hay usos de `NotifyPlayerAttending`, `IgnoreStaffCollisions` ni `TryDispatchColdStorageFetch`.
