# Auditoría ciclo Guardar/Cargar — SaveManager / SaveData

**Alcance:** solo lectura de código (sin ejecutar Unity).  
**Sistemas auditados:** economía, muebles y grilla, parcelas, mesas y comensales esperando, mostrador y platos, ayudante, misiones, capítulos, teléfono, reloj y día.  
**Excluido por instrucción:** `InventoryManager`.  
**Evidencia:** código en `Assets/_Projet/Scripts/...`

## Resumen ejecutivo

El núcleo de persistencia (`SaveManager`/`SaveData`) tiene buenas bases: serialización atómica con `.tmp` + reemplazo, backup `.bak`, preservación de save corrupto, migraciones por versión, `NormalizeCollections()` null-safe y gateo de guardado de sistemas de restaurante cuando la escena activa no es `02_Restaurant`.

Aun así, hay desajustes demostrables de ciclo save/load que pueden duplicar estado, dejar estado obsoleto en memoria o impedir que ciertos datos vuelvan a hidratarse correctamente.

---

## Hallazgos

### 1) Duplicación de platos en mano al guardar/cargar (trabajador)

- **Severidad:** Alta
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1031-1055` — en guardado de restaurante llama `DeliveryCounter.PopulateSaveData(...)` y luego `KitchenActor.PopulateCarrySaveData(...)`.
  - `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:178-199` — `PopulateSaveData` serializa también platos que lleva un trabajador (`WorkerManager.activeWorkers[].carryingDish`) dentro de `data.deliveryCounterDishes`.
  - `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:689-708` — `PopulateCarrySaveData` serializa platos portados por `ActiveActors`/`suspendedCarriers` en `data.kitchenCarriedDishes`.
  - `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:209-241` — `RestoreFromSave` mueve `kitchenCarriedDishes` a `deliveryCounterDishes` y luego instancia/restaura todos los `deliveryCounterDishes`.
- **Escenario concreto:**
  1. El ayudante recoge un plato y lo lleva en mano (worker carrying dish).
  2. Se guarda la partida en restaurante.
  3. `DeliveryCounter.PopulateSaveData` guarda ese plato en `deliveryCounterDishes`; después `KitchenActor.PopulateCarrySaveData` lo guarda otra vez en `kitchenCarriedDishes`.
  4. Al cargar, `RestoreFromSave` fusiona `kitchenCarriedDishes` dentro de `deliveryCounterDishes` y crea una instancia por cada entrada.
- **Impacto:** el mismo plato puede reaparecer duplicado en el mostrador tras cargar. Rompe consistencia de servicio/comandas y puede generar entregas/inventario visual duplicado.
- **Nota de alcance:** el plato del jugador no entra por la ruta de `DeliveryCounter` (solo workers), por eso la duplicación demostrable es la del ayudante.

### 2) La restauración fallida de comensales esperando puede bloquear su persistencia durante toda la sesión

- **Severidad:** Media
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs:114-160` — `Start()` lanza `RestoreWaitingDiners()` una sola vez; `restoredDiners` solo se pone `true` al final del camino exitoso (`linea 152`).
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs:127-138` — `PopulateWaitingDiners` hace `if (!restoredDiners) return;` y solo si ya restauró reemplaza `data.waitingDiners`.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1038` — `SaveManager.SaveGame()` llama a `PopulateWaitingDiners(...)` durante el guardado de restaurante.
- **Escenario concreto:**
  1. En una carga, `RestoreWaitingDiners()` sale temprano porque `build == null` o `save == null` (`linea 148/150`), o por otra salida temprana antes de `restoredDiners = true`.
  2. La corrutina termina (`finally` solo baja `IsRestoringWaitingDiners`) y no vuelve a ejecutarse.
  3. En guardados posteriores, `PopulateWaitingDiners` retorna sin actualizar `waitingDiners`.
- **Impacto:** el save conserva la lista antigua de `waitingDiners` (stale) y deja de capturar nuevos comensales esperando en esa sesión. Puede provocar reaparición de comensales viejos en la siguiente carga o pérdida de los actuales.

### 3) `PreservationManager` no rehidrata en carga/nueva partida y mantiene estado en memoria (DontDestroyOnLoad)

- **Severidad:** Alta
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Managers/PreservationManager.cs:44-62` — singleton `DontDestroyOnLoad`; solo carga en `Start()` (`LoadColdStorageFromSave()` + `ApplyOfflineSpoilage()`).
  - `Assets/_Projet/Scripts/Managers/PreservationManager.cs:679-714` — `SyncToSave()` vuelca `coldStorage`, `storedPreparedDishes` y `perishableTrackers` al `SaveData` actual.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1022-1024` — `SaveGame()` sincroniza preservación antes de serializar.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1193-1211,1239-1257` — `StartNewGame()/ResetSaveData()` crean un save nuevo, pero no notifican ni limpian el estado interno de `PreservationManager`.
- **Escenario concreto:**
  1. El jugador tiene comida en frío/congelador/timers de perecederos en una partida.
  2. Inicia “Nueva partida” (o se crea un save nuevo) sin reiniciar el objeto persistente.
  3. `PreservationManager` conserva sus listas en memoria porque no se suscribe a `OnLoadGame` ni se resetea.
  4. El siguiente `SaveGame()` llama `SyncToSave()` y escribe ese estado viejo dentro del save nuevo.
- **Impacto:** contaminación de partida nueva / estado obsoleto persistido (inventario frío, platos almacenados y trackers de perecederos que no pertenecen a la nueva partida).

### 4) Misiones: recarga incompleta en `OnLoadGame` (relaciones de comerciante/actitud no se rehidratan)

- **Severidad:** Media
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:169-173` — se suscribe a `OnLoadGame`, pero el handler solo ejecuta `ReloadQuestsFromSave()`.
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:185-199` — `ReloadQuestsFromSave()` recarga quests/diarias; no recarga relaciones.
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:235-250` — `LoadMerchantRelationshipsFromSave()` carga `merchantRelationships`, `merchantStoryChapters` y `playerAttitude` (solo se llama en `Start`, línea 171-172).
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs:1920-1953` — `SyncToSave()` sí persiste quests + relaciones + capítulos de comerciante + actitud.
- **Escenario concreto:**
  1. Un save contiene relaciones de comerciante/capítulos de arco/actitud distintos al estado actual en memoria.
  2. Ocurre una recarga/hidratación por `OnLoadGame` (ruta existente del sistema).
  3. Se recargan quests, pero no se rehidratan `merchantRelationships`, `merchantStoryChapters` ni `playerAttitude`.
- **Impacto:** estado narrativo/comercial inconsistente (progreso de relación/actitud no coincide con el save cargado) aunque las misiones sí se recarguen. El guardado posterior puede volver a escribir esa relación obsoleta.
- **Nota:** en el flujo actual el load inicial ocurre en `Awake` de `SaveManager` y `QuestManager` carga relaciones en `Start`, por lo que el caso más riesgoso es una recarga posterior / reutilización del manager.

### 5) Economía: carga solo en `Start` y `StartNewGame` no restaura reputación

- **Severidad:** Media
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Economy/EconomyManager.cs:177-186` — carga `coins` y `reputation` desde save solo en `Start()`.
  - `Assets/_Projet/Scripts/Economy/EconomyManager.cs:311-319` — `ModifyReputation()` escribe en save y dispara evento.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1193-1200` — `StartNewGame()` crea save nuevo y restaura snapshot de monedas (`RestoreCoinsSnapshot`) pero no restaura reputación/estado económico asociado.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:61-68,452-455` — el canal de recarga es `OnLoadGame`; `EconomyManager` no se suscribe.
- **Escenario concreto:**
  1. En una sesión con `EconomyManager` ya vivo, se inicia nueva partida o se hidrata un save distinto por evento de carga.
  2. El manager no refresca por `OnLoadGame`; `StartNewGame()` solo corrige monedas.
- **Impacto:** la reputación (y contadores runtime no serializados de economía) puede quedar arrastrada en memoria respecto al save activo. La UI/juego puede mostrar reputación vieja tras nueva partida o recarga.
- **Observación demostrable:** los acumuladores (`totalDishSales`, `totalRegularTips`, `totalMusicTips`, `lastSpendSource/Amount`) no existen en `SaveData` y se reinician solo en memoria (`ResetAccounting`), por lo que no sobreviven a recarga (pérdida esperable si no son parte del modelo de save).

### 6) Muebles/grilla: restauración abortada ante snapshot inválido congela la persistencia de layout

- **Severidad:** Media
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Building/BuildManager.cs:1376-1402` — si `hasSavedFurnitureLayout` es true pero `SanitizeFurnitureSnapshot` devuelve vacío y el snapshot original no estaba vacío, retorna temprano dejando `furnitureLayoutInitialized = false` y `snapshotCaptureBlocked = true`.
  - `Assets/_Projet/Scripts/Building/BuildManager.cs:1251-1277` — `PopulateSaveData` retorna si `!furnitureLayoutInitialized`.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1025-1029` — `SaveManager` solo captura muebles cuando `build.FurnitureLayoutInitialized` es true.
- **Escenario concreto:**
  1. Un save tiene `hasSavedFurnitureLayout=true` y `placedFurniture` con entradas no resolubles/corruptas (snapshot no vacío).
  2. `RestoreFromSave` sanitiza a vacío y sale por la ruta defensiva.
  3. No se marca layout inicializado ni se reconstruye/captura un layout válido.
- **Impacto:** la sesión queda en estado limbo: no restaura layout desde save y tampoco vuelve a capturar/guardar muebles. La persistencia de muebles/grilla queda congelada para esa sesión.
- **Contraste (lo que sí está bien):** hay protección para snapshot vacío intencional y para “no snapshot” legacy (registra muebles de escena y restaura mesas/sockets).

### 7) Capítulos (CH12): lee progreso desde save pero no lo vuelve a persistir

- **Severidad:** Media
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Narrative/Chapters/Chapter12_CampanaCompleta.cs:63-69` — en `Initialize()` lee `capitulosDesbloqueados`, `estrellasFinales`, `puntuacionFinalTotal`, `finalesPosibles` desde `SaveData`.
  - `Assets/_Projet/Scripts/Narrative/Chapters/Chapter12_CampanaCompleta.cs:91-102` — `LoadCompletion/SaveCompletion` solo sincronizan `campañaGlobalCompletada` (`SyncCampaignCompletion`).
  - `Assets/_Projet/Scripts/Narrative/Chapters/Chapter12_CampanaCompleta.cs:104-120` — `HandleChapterUnlocked/SincronizarCapitulosDesbloqueados` mutan contadores en memoria, sin escritura demostrable a `SaveData`.
- **Escenario concreto:**
  1. El jugador avanza capítulos y CH12 actualiza contadores en memoria.
  2. Se guarda/carga la partida.
  3. En la siguiente carga, CH12 vuelve a tomar los contadores desde `SaveData` (o defaults) porque nunca los escribió.
- **Impacto:** progreso/reporting interno de CH12 (capítulos desbloqueados, estrellas finales, puntuación final, finales posibles) no es round-trip confiable; puede retroceder o quedar en cero.

### 8) Reloj/día: sin suscripción a `OnLoadGame` (depende de orden de `Start`)

- **Severidad:** Baja
- **Archivos/líneas:**
  - `Assets/_Projet/Scripts/Managers/WorldClockManager.cs:82-87` — carga reloj en `Start()` (`LoadClockFromSave()` + evaluación de intervalo).
  - `Assets/_Projet/Scripts/Managers/WorldClockManager.cs:279-347` — `LoadClockFromSave()` es null-safe y migra legado (`worldClockInitialized`, `gameTimeMinutes`, `currentDay`, `dayTimeSeconds`, `dailyMenuSpecials`).
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:1062-1065` — antes de guardar, `SaveManager` sincroniza reloj (`SyncToSave()`).
- **Escenario concreto:**
  1. Si el reloj ya está vivo y ocurre una recarga de datos por `OnLoadGame` (fuera del flujo de arranque normal), no hay handler en `WorldClockManager` para rehidratar minutos/día/especiales.
- **Impacto:** potencial desincronización de hora/día en memoria ante recargas no estándar. En el flujo actual (load en `Awake` de SaveManager, reloj carga en `Start`) queda mayormente cubierto.
- **Puntos positivos:** migración legacy de hora, preservación de 00:00 mediante `worldClockInitialized`, y sincronización previa al guardado.

---

## Comprobaciones por sistema (evidencia rápida)

### Economía
- **Guarda/escribe:** `EconomyManager` modifica `CurrentSave.coins/reputation` en mutaciones (`EconomyManager.cs:200-204,268-272,298-304,314-318`).
- **Lee:** solo en `Start()` (`EconomyManager.cs:177-186`).
- **Null-safe viejo save:** `SaveData` tiene defaults (`coins`, `reputation`) y migración economía (`SaveManager.cs:505-515,1215-1233`).

### Muebles y grilla
- **Guarda:** `BuildManager.PopulateSaveData` serializa muebles, instancia, rotación, superficie/slot y estado sucio de mesa (`BuildManager.cs:1251-1325`).
- **Carga:** `BuildManager.RestoreFromSave` reconstruye/omite/resuelve fallback y restaura mesas/sockets/mostrador (`BuildManager.cs:1376-1499`).
- **Momento correcto:** `InitializeFurnitureLayout()` espera un frame y decide entre snapshot/legacy/nueva partida (`BuildManager.cs:147-229`).
- **Null-safe viejo save:** rutas para `!hasSavedFurnitureLayout` y snapshot vacío intencional; campos nuevos de `PlacedFurnitureData` tienen defaults.

### Parcelas
- **Guarda:** `FarmingManager.PopulateSaveData` (llamado por `SaveManager.SaveGame` en restaurante, `SaveManager.cs:1050-1055`) y también en eventos.
- **Carga:** `RegisterPlot` restaura por parcela; `LoadPlotStates` recorre activas (`FarmingManager.cs:103-122,169-202`).
- **Null-safe viejo save:** `SaveData.cropPlots` normalizado; `RestorePlotFromSave` matchea por gridX/gridY y fallback por plotIndex.

### Mesas y comensales esperando
- **Mesas (estado servido/sucio):** `Table.PopulateAllTablesSaveData` / `RestoreAllTablesFromSave` / auto-restore en `Start` (`Table.cs:480-490,1757-1829`).
- **Comensales esperando:** `CustomerManager.PopulateWaitingDiners/RestoreWaitingDiners` (`CustomerManager.cs:127-207`), guardado llamado por `SaveManager` en restaurante (`SaveManager.cs:1038-1039`).
- **Null-safe:** listas normalizadas (`SaveData.cs:548-550`), checks de null y descarte de entradas inválidas.

### Mostrador y platos
- **Guarda:** `DeliveryCounter.PopulateSaveData` guarda platos en mostrador (y también workers, ver hallazgo #1) (`DeliveryCounter.cs:149-200`).
- **Carga:** `RestoreFromSave` con guard `restoredFromSave`; también llamado desde `BuildManager.RestoreFromSave` (`BuildManager.cs:1489`) y desde `DeliveryCounter.Start()` (`DeliveryCounter.cs:141-147`).
- **Null-safe:** campos térmicos tienen defaults (`ReadyDishSaveEntry`); recursos faltantes se omiten.

### Ayudante
- **Guarda/carga:** `WorkerManager` se suscribe a `OnSaveGame` y `OnLoadGame` (`WorkerManager.cs:48-62`), rehidrata helper con `ReconcileHelper/ApplyHelper` y persiste `workerBlockReasons` en save (`258-285`).
- **Estado de save:** `selectedHelperCharacterID`, `helperChefOutfit`, `workerPolicies`, `workerBlockReasons` existen y se normalizan en `SaveData`.
- **Null-safe:** valida helper/política nulos y hace fallback de outfit.

### Misiones
- **Guarda:** `SyncToSave()` serializa quests activas + relaciones comerciante + actitud (`QuestManager.cs:1920-1953`).
- **Carga:** `OnLoadGame -> ReloadQuestsFromSave -> LoadQuests` (`QuestManager.cs:169-199,986+`).
- **Null-safe:** `SaveData.quests` normalizada, `IndexSavedQuests` fusiona duplicados, defaults en `QuestSaveData`.
- **Brecha:** relaciones/capítulos de comerciante no se rehidratan en `OnLoadGame` (hallazgo #4).

### Capítulos
- **CampaignContract:** suscribe `OnSaveGame/OnLoadGame`, persiste `campaignState` y `campaignObjectives`, e hidrata en load (`CampaignContract.cs:561-679`).
- **CH12:** suscribe en `Initialize`, carga y guarda solo finalización global (`Chapter12_CampanaCompleta.cs:52-102`).
- **Null-safe:** `campaignObjectives` normalizado; parseo de estado con `Enum.TryParse`; CH12 usa defaults si faltan campos.

### Teléfono
- **Modelo de persistencia:** `PhoneShopService` y `PhoneCartService` operan directamente sobre `SaveData.phoneShopOrders/phoneChatMessages/phoneCartItems` (`PhoneShopService.cs:52-66,320+`; `PhoneCartService.cs:11-35`).
- **Carga/guardado:** no requieren hook propio porque viven dentro del `SaveData` serializado por `SaveManager`.
- **Null-safe:** `SaveData.NormalizeCollections()` inicializa las tres listas (`SaveData.cs:570-572`); servicios también reaseguran listas.
- **Observación:** no se observó estado runtime crítico de teléfono fuera de `SaveData` que requiera rehidratación especial (los pedidos usan timestamps UTC en datos guardados).

### Reloj y día
- **Guarda:** `WorldClockManager.SyncToSave()` escribe `gameTimeMinutes/gameDay/currentDay/dayTimeSeconds/worldClockInitialized/dailyMenuSpecials` (`WorldClockManager.cs:332-347`); `SaveManager.SaveGame()` fuerza sync previo (`SaveManager.cs:1062-1065`).
- **Carga:** `LoadClockFromSave()` en `Start()` con migración legacy (`WorldClockManager.cs:279-331`).
- **Null-safe viejo save:** deriva minutos legacy y maneja `worldClockInitialized` para conservar medianoche válida.

---

## Sistemas con persistencia parcial/indirecta (sin bug demostrable adicional)

- **Crafting stations:** se guardan vía `SaveManager -> CraftingManager.PopulateSaveData()` y restauran en `Start`/registro de estación (`CraftingManager.cs:53-55,95-100,130-231`).
- **Cooking stations / appliances / actor carry / surface slots:** guardado centralizado en `SaveManager.SaveGame()` y restauración por `Start/RestoreFromSave/BuildManager` (`SaveManager.cs:1031-1047`).
- **Expansions:** guardado en restaurante y restauración en `Start` de `ExpansionManager` (`ExpansionManager.cs:41-45,222-253`; `SaveManager.cs:1057-1060`).
- **RecipeManager / RecipeMasteryManager:** se suscriben a `OnLoadGame` y sincronizan a `SaveData`; `RecipeMasteryManager` marca dirty, `RecipeManager.SyncToSave` no marca dirty explícitamente (riesgo menor de persistencia diferida si no hay otro dirty trigger).

## No demostrados / descartados

- No se encontró evidencia de ruptura por campos faltantes en saves viejos para los sistemas auditados gracias a defaults + `NormalizeCollections()` + migraciones (`SaveData.cs:536-612`, `SaveManager.cs:558-828`).
- No se evidenció que `SaveManager` guarde estado de restaurante en escenas no-restaurante: hay gates `inRestaurant` y/o `IsNonRestaurantGameplayScene` en las capturas sensibles (mostrador/mesas/sockets/crafting).
- No se auditó `InventoryManager` por instrucción explícita.

## Recomendaciones mínimas (priorizadas)

1. Eliminar la doble serialización de platos portados (elegir una sola fuente: `kitchenCarriedDishes` o la captura en `DeliveryCounter`, no ambas).
2. Hacer que `CustomerManager` marque `restoredDiners=true` también en rutas de salida segura o reintente restauración; evitar bloqueo permanente de `PopulateWaitingDiners`.
3. Añadir rehidratación/reset de `PreservationManager` ante `OnLoadGame`/nueva partida.
4. Completar la recarga de `QuestManager` en `OnLoadGame` con `LoadMerchantRelationshipsFromSave()` (o recarga equivalente).
5. Hacer que `EconomyManager` rehidrate por `OnLoadGame` y que `StartNewGame` restaure también reputación/estado visible.
6. Endurecer `BuildManager.RestoreFromSave` para no dejar el layout en estado no inicializable cuando el snapshot es inválido.
7. Persistir en CH12 los campos que sí consume (o dejar de depender de ellos si son derivados). 

---

**Conclusión:** el guardado/carga funciona en el flujo feliz para la mayoría de sistemas, pero hay inconsistencias concretas en platos en mano, comensales esperando, preservación entre partidas, recarga de misiones/economía y persistencia de algunos metadatos de capítulos. Las correcciones son localizadas y verificables con pruebas de ciclo save->load y save viejo sin campos.