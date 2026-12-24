# QA_GUARDAR_CARGAR — Auditoría de Guardar y Cargar (`02_Restaurant`)

## 1. Alcance
Revisión estática y pruebas EditMode de los sistemas consumidores de `SaveData` / `SaveManager` en `02_Restaurant` (sin modificar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas ni fórmulas de economía, y sin ejecutar Unity).

Áreas auditadas:
1. Muebles colocados y su rotación (`BuildManager`, `GridManager`, `GridObject`)
2. Estaciones con cocción a medias al guardar (`CookingStation`)
3. Expansiones compradas y reapertura de puertas al cargar (`ExpansionManager`, `ExpansionRoomController`, `RestaurantExpansionRoom`)
4. Ayudante contratado (`WorkerManager`)
5. Reloj, día y estado abierto/cerrado (`WorldClockManager`, `RestaurantOperatingManager`)
6. Inventario y cadena de frío (`InventoryManager`, `PreservationManager`)
7. Idempotencia al cargar dos veces seguidas el mismo save

---

## 2. Bugs Confirmados y Corregidos

### Bug 1 — `RestaurantOperatingManager` no reaccionaba a `SaveManager.OnLoadGame`
- **Archivo**: `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- **Causa**: `RestaurantOperatingManager` únicamente leía `SaveManager.Instance.SaveData.restaurantOpen` en `Start()`, sin suscribirse a `SaveManager.OnLoadGame`. Si se recargaba una partida o se disparaba `OnLoadGame` después de `Start()`, `IsOpen` y `State` quedaban desincronizados respecto a `SaveData.restaurantOpen` (p. ej. permanecía `Open` al cargar un save con `restaurantOpen = false`).
- **Corrección**: Se extrajo `RestoreFromSave(SaveData data)` (reiniciando `closingElapsed`, `exitsRequested`, `serviceCloseCompleted` y recalculando `isOpen`, `awaitingWaitingDinersRestore` y `State`) y se suscribió `OnLoadGame` mediante `BindSaveManager()` / `UnbindSaveManager()` en `OnEnable()` / `OnDisable()`.

### Bug 2 — `ExpansionManager` no reaccionaba a `SaveManager.OnLoadGame` ni re-bloqueaba la grilla al recargar
- **Archivo**: `Assets/_Projet/Scripts/Managers/ExpansionManager.cs`
- **Causa**:
  1. `ExpansionManager` solo sincronizaba el save en `Start()` (`SyncWithSaveData()`), sin suscribirse a `SaveManager.OnLoadGame`.
  2. `LoadFromSaveData(SaveData data)` limpiaba `unlockedIDs` pero no llamaba a `ApplyInitialLockState()` antes de aplicar `data.unlockedExpansions`, dejando celdas desbloqueadas en `GridManager` si se cargaba un save distinto con menos expansiones.
- **Corrección**: Se suscribió `LoadFromSaveData` a `SaveManager.OnLoadGame` en `OnEnable()` / `OnDisable()`, y se invocó `ApplyInitialLockState()` al inicio de `LoadFromSaveData` antes de re-aplicar `data.unlockedExpansions`.

### Bug 3 — Comprobación sensible a mayúsculas en puertas de expansión
- **Archivos**: `Assets/_Projet/Scripts/Restaurant/ExpansionRoomController.cs`, `Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs`
- **Causa**: Al consultar `save.unlockedExpansions` en `Start()` / `IsPurchasedInRuntime()`, se usaba `List<string>.Contains(...)` (sensible a mayúsculas/minúsculas), mientras que `ExpansionManager` y `HandleExpansionUnlocked` operan con `OrdinalIgnoreCase`.
- **Corrección**: Se reemplazó por `save.unlockedExpansions.Exists(id => string.Equals(id, expansionId, StringComparison.OrdinalIgnoreCase))`.

### Bug 4 — `WorldClockManager` solo vinculaba `SaveManager.OnLoadGame` en `Start()`
- **Archivo**: `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- **Causa**: `BindSaveManager()` se llamaba únicamente en `Start()` y se desvinculaba en `OnDestroy()`, por lo que una instancia habilitada antes de `Start()` (o en pruebas EditMode que invocan `OnEnable` manualmente) no recibía `OnLoadGame`.
- **Corrección**: Se añadió `BindSaveManager()` en `OnEnable()` (cuando `Instance == this`) y desvinculación en `OnDisable()`.

---

## 3. Áreas Verificadas sin Bugs Bloqueantes
- **`BuildManager` / `GridManager` / `GridObject`**: `PopulateSaveData` y `RestoreFromSave` preservan `gridPosition`, `rotationDegrees` (incluyendo huella `CurrentSizeX` / `CurrentSizeY` para 90°/270°), `instanceID` y montaje en superficies/sockets. `DestroyActiveFurnitureForRestore` destruye los `GridObject` `playerMovable` previos y `SanitizeFurnitureSnapshot` deduplica por `instanceID` o clave legacy, evitando duplicados al cargar dos veces.
- **`CookingStation`**: `PopulateAllStationsSaveData` y `RestoreStationState` persisten la cocción a medias (`currentRecipeID`, `currentTimer`, `totalTimer`, `isCooking`) sin volver a descontar ingredientes (`ConsumeIngredients` solo ocurre en `CommitCooking`), sin perder ni duplicar platos y protegiendo contra doble restauración mediante `currentState != StationState.Idle`.
- **`WorkerManager`**: `Start()` vincula `OnLoadGame` y `ReconcileHelper` / `ApplyHelper` mantiene exactamente un ayudante activo coincidente con `selectedHelperCharacterID`, despawnando extras al recargar dos veces.
- **`InventoryManager` / `PreservationManager`**: `LoadFromSaveOrDefaults` y `LoadColdStorageFromSaveData` limpian sus colecciones en memoria y reconstruyen entradas independientes desde `SaveData`, manteniendo cantidades exactas al cargar dos veces seguidas.

---

## 4. Archivos Modificados y Creados
- **Modificados**:
  - `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
  - `Assets/_Projet/Scripts/Managers/ExpansionManager.cs`
  - `Assets/_Projet/Scripts/Restaurant/ExpansionRoomController.cs`
  - `Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs`
  - `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- **Creados**:
  - `Assets/_Projet/Scripts/Core/Editor/GuardarCargarEditModeTests.cs`
  - `Reports/L4_12/AGY/QA_GUARDAR_CARGAR.md`

---

## 5. Pruebas EditMode Agregadas (`GuardarCargarEditModeTests.cs`)
Categoría `[Category("L4_12_QA_GUARDAR_CARGAR")]`, usando `MockSaveManager` en memoria (sin escritura a disco), limpieza previa de singletons con `DestroyImmediate`, instanciación en `GameObject` inactivos sin invocar `Awake` de managers `DontDestroyOnLoad`, `OnEnable` manual y `TearDown` con `try/finally`:
1. `MueblesColocados_RotacionYPosicion_SeRestauranSinDuplicadosAlCargarDosVeces`
2. `CookingStation_CoccionAMedias_NoPierdeNiDuplicaNiRecobraIngredientes`
3. `ExpansionesCompradas_ReabrenPuertasYDesbloqueanAlCargarInclusoCaseInsensitive`
4. `AyudanteContratado_ReapareceUnaSolaVez_AlCargarDosVeces`
5. `RelojDiaYEstadoRestaurante_SeRestauranCoherentemente_AlCargarDosVeces`
6. `InventarioYFrio_SeRestauranSinUnidadesDeMasNiDeMenos_AlCargarDosVeces`

> **Nota de ejecución**: Unity no fue ejecutado por restricción explícita de la tarea; las pruebas quedaron listas para su ejecución en EditMode Test Runner.
