# QA_RENDIMIENTO_FRAME — Costos por frame (Android)

- **Fecha**: 2026-12-23
- **Alcance**: `Assets/_Projet/Scripts/Customers`, `Assets/_Projet/Scripts/Cooking`, `Assets/_Projet/Scripts/Workers`, `Assets/_Projet/Scripts/Restaurant`.
- **Reglas respetadas**: sin ejecutar Unity, sin git, sin tocar arte/escenas/`QuestSO`/`SaveData`/fórmulas de precios o tiempos, sin tocar `Scripts/UI` ni `Scripts/Phone`.
- **Método**: lectura de todos los `Update`/`LateUpdate`/`FixedUpdate` de las 4 carpetas (12 métodos en total), de sus rutinas de corrutina con `yield return null`/`WaitForFixedUpdate`, y búsqueda de `FindObjectOfType`/`FindObjectsOfType`/`FindAnyObjectByType`/`FindObjectsByType`/`GameObject.Find`/`Resources.Load`/`GetComponent`/LINQ/`new List`/`Debug.Log` en esas rutas.

## Resumen ejecutivo

El código de gameplay de estas 4 carpetas ya llega mayormente optimizado: las búsquedas de escena están en arranque, guardado/carga, eventos o con caché + reintento acotado; no hay `Debug.Log` ni LINQ dentro de los `Update`; no hay `new List` por frame. El único patrón claro de basura por frame encontrado fue `new WaitForFixedUpdate()` dentro de los bucles de caminata (se ejecuta en **cada paso físico** de cada cliente/ayudante/chef en movimiento). Se corrigió en 3 archivos y se agregó una prueba EditMode de regresión.

## Cambios aplicados

| Archivo:línea | Antes | Después | Riesgo |
| :--- | :--- | :--- | :--- |
| `Assets/_Projet/Scripts/Customers/CustomerController.cs:3102` (campo en 3174) | `yield return new WaitForFixedUpdate();` dentro del bucle de ruta física del cliente | `yield return _waitForFixedUpdate;` con `private static readonly WaitForFixedUpdate _waitForFixedUpdate = new WaitForFixedUpdate();` | **Muy bajo**. `WaitForFixedUpdate` es una instrucción de espera sin estado; se puede compartir entre corrutinas concurrentes. Mismo tipo, mismo timing, sin cambio de comportamiento ni de fórmulas. |
| `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:784` (campo en 25) | `yield return new WaitForFixedUpdate();` en el bucle de caminata del chef/ayudante | `yield return _waitForFixedUpdate;` (instancia estática reutilizada) | **Muy bajo**. Idéntico razonamiento. |
| `Assets/_Projet/Scripts/Workers/WorkerController.cs:1610` (campo en 78) | `yield return new WaitForFixedUpdate();` en el bucle de navegación del ayudante | `yield return _waitForFixedUpdate;` (instancia estática reutilizada) | **Muy bajo**. Idéntico razonamiento. |

Impacto: a 50 Hz de física, cada actor caminando generaba ~50 objetos pequeños por segundo; ahora no genera ninguno. Con varios clientes/ayudantes móviles se elimina la mayor fuente de GC por frame de estas carpetas.

## Prueba EditMode agregada

`Assets/_Projet/Scripts/Core/Editor/QaRendimientoFrameEditModeTests.cs` (categoría `VDC_L4_12_QA_RENDIMIENTO`):

1. `WalkLoops_ReuseWaitForFixedUpdate_InsteadOfAllocatingPerPhysicsStep`: falla si vuelve a aparecer `yield return new WaitForFixedUpdate` en scripts runtime de las 4 carpetas (excluye subcarpetas `Editor`).
2. `UpdateLikeMethods_DoNotRunSceneSearchesOrResourceLoads`: extrae el cuerpo de cada `Update`/`LateUpdate`/`FixedUpdate` y falla si contiene `FindObjectOfType`, `FindObjectsOfType`, `FindAnyObjectByType`, `FindFirstObjectByType`, `FindObjectsByType`, `GameObject.Find(` o `Resources.Load`.

Es una guarda de fuente (mismo estilo que `HUDFixEditModeTests`), no necesita escena ni Play Mode.

## Hallazgos verificados que ya están mitigados (no se cambiaron)

| Archivo:línea | Patrón | Por qué está bien |
| :--- | :--- | :--- |
| `Restaurant/DoorController.cs:124-138` | `FindAnyObjectByType` en proximidad | Sondeo con throttle de 0.12 s y jugador cacheado (`_cachedPlayer`, 128), con invalidación automática al destruirse (146-155). |
| `Restaurant/Table.cs:483-558` | `FindObjectsByType<Table>` de respaldo | Registro estático `ActiveTables` mantenido por ciclo de vida (FIX_RENDIMIENTO_MESAS); el `Find` solo corre en EditMode o si el registro está vacío (501-503). |
| `Restaurant/DeliveryCounter.cs:107-124` | `FindObjectsByType<Table>` | Solo como respaldo si `BuildManager.Instance == null`; se invoca por entrega, no por frame. |
| `Restaurant/FurnitureSocketHost.cs:1261-1322` | `FindObjectsByType` | Exclusivo de guardado/carga (`PopulateAllSurfaceSlotsSaveData`/`Restore...`). |
| `Restaurant/Table.cs:1965-1998`, `2000-2020` | `FindObjectsByType<Table>` | Exclusivo de guardado/carga. |
| `Restaurant/ExpansionRoomController.cs:137-147` | `GameObject.Find` + `FindObjectsByType` | Solo al reconstruir colisionadores de muro (evento de desbloqueo). |
| `Restaurant/RestaurantExpansionRoom.cs:147-158` | `GameObject.Find` | Resultado cacheado (`cachedSharedWallCollider`); se ejecuta por trigger, no por frame. |
| `Workers/WorkerSupplyMonitor.cs:36-43` | `FindAnyObjectByType` | Solo en bootstrap `RuntimeInitializeOnLoadMethod`. |
| `Customers/CustomerController.cs:359-416`, `690-745` | Update del cliente | Layout de burbuja cacheado; vecinos recalculados cada 0.15 s (715); barra de paciencia solo se toca si el ratio cambia (374-401). |
| `Customers/CustomerController.cs:447-457` | Match de gustos musicales | Cacheado por género; `IsGenreCompatible` (que sí asigna strings) solo corre al cambiar de canción. |
| `Cooking/CookingStation.cs:203-230` | Update de estación | Pulso de FX con throttle 0.066 s y `TryGetComponent` solo bajo guarda. |
| `Cooking/MicrowaveStation.cs:83-97` | Update del microondas | `TryGetComponent` solo si `adapter == null`; el resto son lecturas de estado. |
| `Cooking/KitchenActor.cs:801-816` | LateUpdate del actor | `playerSpriteRenderer` cacheado; solo busca si es nulo. |
| `Workers/WorkerController.cs:348-359` | LateUpdate del ayudante | Búsqueda del renderer con bandera `characterRendererLookupExhausted` (70). |
| `Restaurant/TableNumberDisplay.cs:37-46` | Update del cartel de mesa | Solo refresca cuando cambia el estado de pedido o el número (los `Resources.Load` de 107-114 ocurren por cambio, no por frame). |
| `Cooking/ApplianceWorkstation.cs:75-82` | Update del electrodoméstico | Aritmética escalar; sin asignaciones. |
| `Cooking/FoodMotionAnimator.cs:156-187`, `444-490` | Update del animador de comida | Solo structs (`Vector3`, `Color`); vapor reutiliza objetos inactivos (66-68). |

## Falsos positivos (verificados y descartados)

- **`Resources.Load` en `TableNumberDisplay.cs:107-114`, `Table.cs:1353/1492/2082`, `DeliveryCounter.cs:600-602`**: se ejecutan al cambiar de estado o al inicializar, no en `Update`.
- **`Debug.Log` en las 4 carpetas** (p. ej. `WorkerController.cs:146`, `CustomerController.cs:1473`, `MiseEnPlacePlanner.cs:231`): ninguno está dentro de `Update`/`LateUpdate`/`FixedUpdate`; además `WorkerController.ReportBlockReason` solo interpola texto bajo `#if UNITY_EDITOR || DEVELOPMENT_BUILD` y si la razón cambió (143-148).
- **LINQ**: `MiseEnPlacePlanner.TotalEstimatedTime` (51) es una propiedad de UI; `RecipeSubstitutionService.cs:111`, `ShiftSummaryService.cs:175-187/275/287` corren por evento (resumen de turno/sustituciones), no por frame.
- **`GetComponent` en `WorkerController.cs:332`**: está bajo `if (navigationBody == null)`; es el patrón cacheado (ver pendientes).
- **`FindObjectsByType` en `Workers/WorkerController.cs:1397`**: respaldo defensivo de `NotifyPlayerAttending` cuando no hay `WorkerManager` (evento, no frame).

## Pendientes (no corregidos: no son claros/seguros o están fuera del caso per-frame)

1. `Workers/WorkerController.cs:332` — `GetComponent<Rigidbody2D>()` se reintenta cada frame mientras `navigationBody` sea nulo (p. ej. si al prefab le faltara el componente). Añadir una bandera "búsqueda agotada" cambiaría el comportamiento si el componente se agrega dinámicamente; no se tocó.
2. `Cooking/KitchenActor.cs:801-816` — `player.GetComponent<SpriteRenderer>()` se reintenta si el jugador no tiene renderer. Mismo caso límite.
3. `Customers/CustomerController.cs:1007-1025` (`ResolveCharacterRenderer`) — si el cliente no tuviera ningún `SpriteRenderer`, `GetComponentsInChildren` asignaría un arreglo por frame. En la práctica `characterRenderer` se resuelve en `Awake` (349), por lo que la ruta no se ejecuta; una bandera de agotado podría romper la asignación tardía de apariencia.
4. `Cooking/MicrowaveStation.cs:85` y `Cooking/CookingStation.cs:216-217` — `TryGetComponent` se reintenta con throttle si el componente/FX no existe. Costo acotado y bajo.
5. `Workers/WorkerController.cs:911-978` (`CollectWaitingRecipes`) — asigna 1-3 `List` por tick de pensamiento (0.4 s) del ayudante. No es por frame; convertir a buffers reutilizables requiere tocar el contrato del método y se dejó documentado.
6. `Restaurant/ServiceCartFunction.cs:112` — `new List<DishInstance>` por refresco de marcadores (throttled por `RefreshIntervalSeconds`), no por frame.
7. `Restaurant/TableNumberDisplay.cs:107-114` — `Resources.Load` por cambio de número/estado; un caché estático de sprites lo evitaría, pero no es un costo por frame.
8. `Cooking/KitchenActor.cs:549` (`ShowTool`, llamada desde `LateUpdate` 801) — `HasParameter`/`SetFloat` con nombres string hacen hash por paso; es CPU menor, no GC, y optimizarlo toca la API del animador.

## Verificación

- No se ejecutó Unity (según instrucción; lo corre Claude después).
- Ediciones aplicadas con búsqueda/reemplazo exacta y confirmadas por grep: las 3 únicas asignaciones por paso (`yield return new WaitForFixedUpdate()`) de `Assets/_Projet/Scripts` fueron reemplazadas por una instancia estática reutilizable (la restante está en un test Editor: `WorkerTaskRoutineEditModeTests.cs:74`).
- La prueba EditMode nueva quedó en `Assets/_Projet/Scripts/Core/Editor/` (ensamblado de editor del proyecto), lista para ejecutarse en batch.
