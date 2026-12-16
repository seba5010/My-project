# Auditoría del Ciclo de Juego entre Escenas — D20

- **Fecha:** 2026-12-16
- **Agente:** Antigravity (Gemini 4 Neon)
- **Alcance:** Flujo completo tras la separación canónica R1/R37:
  `02_Restaurant` → `05_Vicuna` → `04_ShopInterior` → `05_Vicuna` → `02_Restaurant`
- **Restricciones respetadas:** Solo lectura sobre `PlazaCompositionBuilder.SceneSplitR1.cs`, `ShopTransitionManager.cs` y escenas `.unity`; cero cambios en PNG/arte; cero ejecución de Unity.

---

## 1. Decisión de Diseño: Simulación del Restaurante mientras el Jugador está en la Ciudad

### Decisión adoptada
**Pausar la llegada y simulación física de comensales mientras el jugador se encuentra fuera de `02_Restaurant` (`05_Vicuna` y `04_ShopInterior`), manteniendo activo el reloj global (`WorldClockManager`) y el avance por timestamp real de cultivos (`CropPlot`) y cocciones/equipos persistidos (`CookingStation`, `ApplianceWorkstation`, `CraftingStation`).**

### Justificación (opción más simple y robusta)
1. **Cero estados fantasma ni desincronización de economía/inventario:** Simular comensales de forma abstracta en segundo plano sin `GridManager`, `Table`, `DeliveryCounter` ni `CookingStation` cargados obligaría a duplicar en un segundo motor paralelo toda la lógica de elegibilidad de menú (`RecipeManager.IsRecipeOrderable`), consumo de ingredientes (`InventoryManager`), propinas, paciencia, maestría, misiones (`QuestManager`), estadísticas del día (`DayStatsTracker`) y reputación. Un simulador paralelo duplica reglas de negocio y genera drift silencioso (o pérdida inesperada de ingredientes y reputación mientras el jugador conversa con un comerciante).
2. **Experiencia cozy justa:** El jugador puede salir a Vicuña, recorrer la plaza, conversar con comerciantes y entrar a tiendas (`04_ShopInterior`) sin recibir penalizaciones de paciencia/reputación por clientes sin atender.
3. **Coherencia arquitectónica con R15, R19 y R37:**
   - `CustomerManager` y `WorkerManager` ya son exclusivos de `02_Restaurant` (`RestaurantBootstrap.EnsureCoreManagers` no los crea en `05_Vicuna`).
   - `WorldClockManager` es `DontDestroyOnLoad`, de modo que la hora del día, la fase visual y el horario comercial de puestos siguen corriendo de forma continua en todas las escenas.
   - Al salir de `02_Restaurant`, se guarda el estado (`SaveGame()`), los clientes activos se devuelven limpiamente al pool sin penalizar reputación, el ayudante libera todas sus reservas atómicamente (R19) y `OrderBoardService` purga las comandas ligadas a instancias de `02_Restaurant`.
   - Al regresar a `02_Restaurant`, el restaurante conserva su estado `restaurantOpen`, muebles, cultivos (avanzados por timestamp UTC), estaciones en cocción, mesas y platos listos; si estaba abierto, `CustomerManager` reanuda la admisión gradualmente respetando `openGraceSeconds = 3s`.
4. **Extensibilidad futura sin deuda técnica:** Si después de 1.0 se desea un ingreso pasivo del ayudante, puede agregarse como una función pura de resumen al regresar a `02_Restaurant` calculada sobre el delta de `WorldClockManager`, sin contaminar el ciclo de vida de escenas ni el pool.

---

## 2. Inventario de Hallazgos (`archivo:linea`)

### P0 — Críticos (rompen datos, escena o audio en el primer ciclo)

| ID | Severidad | Archivo y línea | Problema detectado | Estado D20 |
| :--- | :---: | :--- | :--- | :---: |
| **D20-01** | **P0** | `Assets/_Projet/Scripts/Save/SaveManager.cs:890-921`<br>`Assets/_Projet/Scripts/Restaurant/Table.cs:1657-1664`<br>`Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:957-964`<br>`Assets/_Projet/Scripts/Managers/CraftingManager.cs:125-133` | **Corrupción/borrado del estado del restaurante al autosave en `05_Vicuna` o `04_ShopInterior`:** `SaveManager.SaveGame()` ejecuta incondicionalmente los serializadores de escena del restaurante. `Table.PopulateAllTablesSaveData`, `FurnitureSocketHost.PopulateAllSurfaceSlotsSaveData` y `CraftingManager.PopulateSaveData` hacen `.Clear()` sin verificar si la escena activa es `02_Restaurant` (y `CraftingManager` sí se instanciaba en `05_Vicuna` con `activeStations` vacío). Un autosave (60s), pausa o cierre desde la ciudad o una tienda borra platos servidos en mesas, objetos en slots de superficie y trabajos de crafteo. | **Corregido** |
| **D20-02** | **P0** | `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:300-417` *(solo reportado)*<br>`Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:92-97`<br>`Assets/_Projet/Scripts/NPC/RestaurantDoorTrigger.cs:52-58` | **Falta de autosave antes de cambiar de escena:** `ShopTransitionManager` (`ExitRestaurantToVicuna`, `EnterRestaurantFromVicuna`, `EnterShop`, `ExitShop`) llama solo `MarkDirty()`, pero nunca `SaveManager.ExistingInstance?.SaveGame()` antes de `SceneManager.LoadScene(...)`. Al salir de `02_Restaurant`, cocciones en curso, platos en mostrador/mesas y cultivos recientes se pierden si no coincidió el autosave de 60s. | **Mitigado** en `RestaurantExitDoorTrigger` y `RestaurantDoorTrigger` + **Reportado** para `ShopTransitionManager` |
| **D20-03** | **P0** | `Assets/_Projet/Scripts/Core/ObjectPoolManager.cs:26,114-115`<br>`Assets/_Projet/Scripts/Managers/CustomerManager.cs:84-88,141-148`<br>`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:79-101` | **Clientes fantasma sobreviven al pasar a `05_Vicuna`:** `ObjectPoolManager` es `DontDestroyOnLoad` y emparenta todos los clientes spawneados bajo `-- Pool [Customers] --`. `CustomerManager.OnDestroy()` no devolvía los `activeCustomers` al pool ni limpiaba `Instance = null`. Al salir a `05_Vicuna`, los clientes seguían vivos y caminando en la ciudad con `assignedTable == null`; al volver a `02_Restaurant`, el nuevo `CustomerManager` arrancaba con `activeCustomers` vacío mientras los clientes antiguos seguían activos. Además `CustomerManager.Start()` no excluía `04_ShopInterior`. | **Corregido** |
| **D20-04** | **P0** | `Assets/_Projet/Scripts/UI/PhoneUIController.cs:233-237,255-256`<br>`Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs:54-55`<br>`Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:119-148`<br>`Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:120-199` | **Radio Elqui se corta en cada cambio de escena (viola R37):** `CustomRadioManager` y `UnifiedMusicHub` se adjuntaban al GameObject `VillaPhone_Runtime` (sin `DontDestroyOnLoad`). Al pasar `02_Restaurant → 05_Vicuna → 04_ShopInterior → 05_Vicuna → 02_Restaurant`, `VillaPhone_Runtime` se destruye, `CustomRadioManager.OnDestroy()` aborta el stream, detiene el `AudioSource` y reanuda el BGM genérico. | **Corregido** (host persistente dedicado `RadioElqui_Persistent` con `DontDestroyOnLoad` en PlayMode; `PhoneUIController` se enlaza sin duplicar ni destruir la radio) |

### P1 — Altos (referencias `null`, eventos huérfanos o re-ejecución rota tras volver al restaurante)

| ID | Severidad | Archivo y línea | Problema detectado | Estado D20 |
| :--- | :---: | :--- | :--- | :---: |
| **D20-05** | **P1** | `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:88,469,717-736` | **Doble invocación de `EnsurePlayerAvatarAndHelper()` en `SetupMVP()`:** Se llamaba primero dentro de `EnsureCoreManagers()` (L469) y de nuevo en `SetupMVP()` (L88). La primera llamada consumía `ShopTransitionManager.ConsumePendingSpawnPosition(...)` poniendo `HasReturnPosition = false`, por lo que la segunda llamada podía sobrescribir la posición restaurada del jugador. | **Corregido** |
| **D20-06** | **P1** | `Assets/_Projet/Scripts/UI/OrderBoardService.cs:23,36,122,151,278-318`<br>`Assets/_Projet/Scripts/UI/OrderBoardUI.cs:72-120` | **Comandas huérfanas con `Table`/`CustomerController` destruidos y eventos sin R34:** `OrderBoardService` es `DontDestroyOnLoad`, pero nunca purgaba `_activeOrders` al descargar `02_Restaurant`, dejando órdenes apuntando a objetos `null`. Tampoco aplicaba R34 al invocar `OnOrdersChanged` y `OnOrderFinalized`. `OrderBoardUI` no cerraba el panel al cambiar a una escena no restaurante. | **Corregido** |
| **D20-07** | **P1** | `Assets/_Projet/Scripts/Managers/AudioManager.cs:75-109,196-204` | **Fuga de lambdas en `GameEvents` y falta de `OnDestroy`:** `AudioManager.RegisterEvents()` suscribía 6 lambdas anónimas imposibles de desuscribir y carecía de `OnDestroy()` para limpiar `_instance` y desuscribir eventos. Además, un duplicado en un GameObject compartido llamaba `Destroy(gameObject)` en vez de `Destroy(this)`. | **Corregido** |
| **D20-08** | **P1** | `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs:59-101` | **Pérdida de suscripción a `RestaurantOperatingManager` tras viajar a Vicuña:** `Narrative.CustomRadioManager` es `DontDestroyOnLoad`, pero solo se suscribía a `RestaurantOperatingManager.Instance.OnOperatingPhaseChanged` una vez en `Start()`. Al volver a `02_Restaurant` se crea un nuevo `RestaurantOperatingManager` y la radio local deja de generar titulares al cierre de turno; tampoco limpiaba `Instance = null` en `OnDestroy()`. | **Corregido** |
| **D20-09** | **P1** | `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:419-423,457-461` | **Managers exclusivos de restaurante creados en `05_Vicuna`:** `CraftingManager` y `TableNumberingService` se creaban también en la ciudad, contribuyendo al riesgo de sobrescritura en `SaveGame()` y trabajo innecesario. | **Corregido** |

### P2 — Medios (higiene de singletons, R34 en eventos estáticos y reportes en archivos de solo lectura)

| ID | Severidad | Archivo y línea | Problema detectado | Estado D20 |
| :--- | :---: | :--- | :--- | :---: |
| **D20-10** | **P2** | `Assets/_Projet/Scripts/Economy/EconomyManager.cs:69-89`<br>`Assets/_Projet/Scripts/Managers/WorkerManager.cs:101,116` | **Brecha R34 en eventos estáticos auxiliares:** `EconomyManager.RaiseCoinsEarned` hacía `try-catch` pero no omitía `d.Target is UnityEngine.Object unityObj && unityObj == null`. `WorkerManager.OnWorkersChanged?.Invoke()` no recorría `GetInvocationList()` ni protegía contra suscriptores destruidos. (`GameEvents.cs:9-30` sí cumple R34 correctamente). | **Corregido** |
| **D20-11** | **P2** | `Assets/_Projet/Scripts/Managers/WorldClockManager.cs:64-75`<br>`Assets/_Projet/Scripts/UI/DayNightClockUI.cs:30-58`<br>`Assets/_Projet/Scripts/Managers/ExpansionManager.cs:22-33`<br>`Assets/_Projet/Scripts/Progression/ProgressionManager.cs:18-28`<br>`Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs:55-66`<br>`Assets/_Projet/Scripts/Managers/CraftingManager.cs:31-43`<br>`Assets/_Projet/Scripts/Core/GameManager.cs:23-33` | **Singletons sin limpieza de `Instance` en `OnDestroy()`:** Al descargarse la escena, sus propiedades `Instance` dependían únicamente del fake-null de Unity, generando fragilidad en recargas rápidas y tests EditMode. Además `WorldClockManager` podía quedar pausado si un modal bloqueante era destruido por cambio de escena. | **Corregido** |
| **D20-12** | **P2** | `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:280-287,300-417` | **Solo reportado (archivo excluido de edición en D20):**<br>1) `EnterShop`, `ExitShop`, `ExitRestaurantToVicuna` y `EnterRestaurantFromVicuna` no llaman a `SaveManager.ExistingInstance?.SaveGame()` antes de `SceneManager.LoadScene(...)` (las puertas de restaurante ya quedaron cubiertas desde los triggers, pero conviene centralizarlo también en `ShopTransitionManager` para `EnterShop`/`ExitShop`).<br>2) `ConsumePendingSpawnPosition(string activeSceneName, out Vector3 spawnPos)` no valida que `ReturnSceneName` coincida con `activeSceneName` antes de consumir `ReturnPosition`, por lo que un salto inesperado a otra escena podría consumir coordenadas destinadas a otra escena. | **Solo reportado** (próxima tarjeta sobre `ShopTransitionManager`) |

### Verificaciones en verde (sin defecto encontrado)
- **`GameEvents.cs:9-30` (R34):** `SafeInvoke` recorre `GetInvocationList()`, omite `d.Target is UnityEngine.Object u && u == null` y aísla excepciones con `try-catch`.
- **`WorkerController.cs:188-216` (R19):** `OnDisable()` y `OnDestroy()` invocan `ReleaseReservations()`, limpiando `currentlyReservedDish`, `currentlyReservedDinerOrder`, `isCleaningReserved`, `isOrderTakingReserved` y `KitchenActor.CancelTask()`.
- **`WorldClockManager.cs:64-100`:** Es `DontDestroyOnLoad`, conserva día/minuto/franja sin reiniciarse entre escenas y persiste en `SaveManager.SaveGame()` (L924).
- **`MainCameraCache.cs:13-22`:** Verifica `_cached != null && _cached.isActiveAndEnabled && _cached.CompareTag("MainCamera")` antes de devolver la cámara cacheada, evitando referencias nulas tras cambiar de escena.
- **`ShopInteriorController.cs:73-125` + `ShopTransitionManager.cs:167`:** Suspende canvases externos al entrar a `04_ShopInterior` y los restaura al volver a `05_Vicuna` o `02_Restaurant`, sin duplicar HUD.
- **`TutorialManager.cs:55-129`:** Lee su estado autoritativo de `SaveManager.CurrentSave`, limpia eventos en `OnDestroy()` y mantiene el bloqueo de salida R37 correctamente.
- **`InventoryManager.cs` y `EconomyManager.cs`:** Se rehidratan consistentemente desde `SaveManager.CurrentSave` en cada escena (`02_Restaurant`, `05_Vicuna`, `04_ShopInterior`) y sincronizan cambios en caliente al save en memoria.

---

## 3. Matriz de Ciclo de Vida de Managers en el Flujo de Escenas

| Manager / Servicio | Persistencia | Escenas donde opera | Comportamiento tras D20 |
| :--- | :--- | :--- | :--- |
| `SaveManager` | `DontDestroyOnLoad` (dedicado) | Todas | Autosave protege datos de `02_Restaurant` cuando se guarda desde `05_Vicuna` o `04_ShopInterior`. |
| `WorldClockManager` | `DontDestroyOnLoad` | Todas | Avanza continuamente sin reiniciarse; `OnDestroy` limpia `Instance`. |
| `AudioManager` | `DontDestroyOnLoad` | Todas | Sin fuga de lambdas en `GameEvents`; destruye solo componente duplicado si comparte GO. |
| `Phone.CustomRadioManager` + `UnifiedMusicHub` | `DontDestroyOnLoad` (`RadioElqui_Persistent`) | Todas | La música de Radio Elqui **no se corta ni duplica** al pasar restaurante ↔ ciudad ↔ tienda. |
| `Narrative.CustomRadioManager` | `DontDestroyOnLoad` | Todas | Se re-suscribe automáticamente al nuevo `RestaurantOperatingManager` al volver a `02_Restaurant`. |
| `OrderBoardService` | `DontDestroyOnLoad` | Datos en `02_Restaurant` | Purga comandas huérfanas al salir de `02_Restaurant` y usa invocación segura R34. |
| `ObjectPoolManager` | `DontDestroyOnLoad` | Todas | `CustomerManager.OnDestroy()` devuelve todos los clientes activos al pool al salir de `02_Restaurant`. |
| `CustomerManager` / `WorkerManager` / `GridManager` / `BuildManager` / `FarmingManager` / `CraftingManager` | Por escena | Solo `02_Restaurant` | No se instancian en `05_Vicuna`; al salir de `02_Restaurant` liberan reservas (R19), devuelven clientes al pool y limpian `Instance`. |
| `EconomyManager` / `InventoryManager` / `ProgressionManager` / `QuestManager` / `TutorialManager` | Por escena (respaldados por `SaveData`) | `02_Restaurant`, `05_Vicuna` (y economía/inv/prog en `04_ShopInterior`) | Hidratan desde `SaveManager.CurrentSave` y limpian `Instance` y eventos en `OnDestroy()`. |
| `PhoneUIController` / `HUDController` / `DayNightClockUI` | Por escena | `02_Restaurant`, `05_Vicuna` | Se construyen limpiamente por escena sin duplicar canvases; `PhoneUIController` se conecta a la instancia persistente de Radio Elqui. |
