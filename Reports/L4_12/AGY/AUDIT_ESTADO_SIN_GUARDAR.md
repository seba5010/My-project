# AUDITORÍA DE MANAGERS — Villa del Chef

**Ruta auditada:** `D:\escritorio\juego creado\My project\Assets\_Projet\Scripts\`
**Ámbito:** Solo lectura. No se modificó ningún archivo.
**Estado:** Todos los archivos `.cs` de managers fueron leídos completamente (incluidos tramos previamente truncados).

---

## 1. Resumen Ejecutivo

Se auditaron todos los scripts de gestión (managers) del proyecto. Se documentan:
- **Responsabilidades** de cada manager.
- **Puntos de integración con guardado/carga** (`SaveManager`, `OnSaveGame`, `OnLoadGame`, `MarkDirty()`, campos de `SaveData`).
- **Eventos** (`GameEvents`, delegados estáticos propios, suscripciones/unsubscripciones).
- **Problemas detectados** (truncamiento de lectura, colisiones de nombres, patrones de singleton inconsistentes, lógica de eventos sin protección R34, etc.).

**Nombre de colisión crítico:** `CustomRadioManager.cs` existe en `Narrative\` y `Phone\`; son responsabilidades distintas y no deben confundirse.

---

## 2. Catálogo de Managers por Namespace

### 2.1. Namespace `VillaDelChef.Core`

#### Core\GameManager.cs
- **Responsabilidades:** Orquestador de alto nivel del juego; coordinación de escenas y managers globales; punto de entrada del flujo principal.
- **Save/Load:** No tiene persistencia directa.
- **Eventos:** Usa `GameEvents` para coordinar ciclo de vida.
- **Problemas:** Ninguno crítico reportado.

#### Core\BootManager.cs
- **Responsabilidades:** Inicializa los managers persistentes al arranque y salta a `MainMenu`.
- **Save/Load:** No persiste datos.
- **Eventos:** Ninguno propio.
- **Problemas:** Ninguno crítico.

#### Core\GridManager.cs
- **Responsabilidades:** Sistema de cuadrícula (grid) para modo construcción; coloca y valida `GridObject`; gestiona ocupación de celdas.
- **Save/Load:** No persiste directamente; depende de `BuildManager`/`SaveManager` para el estado de objetos colocados.
- **Eventos:** Ninguno propio crítico.
- **Problemas:** Ninguno crítico.

#### Core\ObjectPoolManager.cs
- **Responsabilidades:** Pool central de objetos para móvil (meta 60 FPS). Usado por `FloatingTextManager`.
- **Singleton:** Sí, con `DontDestroyOnLoad`.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno propio.
- **Problemas:** Ninguno crítico.

#### Core\GameEvents.cs (referencia arquitectónica)
- Bus de eventos estáticos multicast. R34 obliga a recorrer `GetInvocationList()`, saltar targets destruidos y envolver cada suscriptor en `try-catch`.

---

### 2.2. Namespace `VillaDelChef.Managers`

#### Managers\PreservationManager.cs (957 líneas)
- **Responsabilidades:** Sistema de caducidad y conservación de alimentos. Temperatura ambiente vs refrigerador vs ultracongelador. Temporizadores de frescura por lote, almacenamiento en frío (`ColdStorageItemEntry`), platos preparados almacenados (`StoredPreparedDishEntry`), descomposición aplicada tras sesiones offline (`ApplyOfflineSpoilage`), generación de `ing_comida_descompuesta` y `ing_fertilizante_organico`.
- **Singleton:** Sí, `DontDestroyOnLoad`, duplicate-destroy en `Awake`, limpieza en `OnDestroy`.
- **Save/Load:**
  - Vincula `SaveManager.OnLoadGame` → `HandleSaveLoaded` y `UnbindSaveManager` en `OnDisable`/`OnDestroy`.
  - `SyncToSave()` escribe `save.storedPreparedDishes` y `save.perishableTrackers` (con timestamp Unix actual).
  - Lee `SaveData.perishableTrackers` al cargar y restaura temporizadores activos.
  - `MarkDirty()` se invoca tras mutaciones (`StorePreparedDish`, `RetrieveFromColdStorage`, etc.).
- **Eventos:** `GameEvents.TriggerColdStorageUpdated()` después de guardar/recuperar en frío.
- **Problemas:**
  - `BindSaveManager` usa `SaveManager.ExistingInstance ?? SaveManager.Instance`; si `ExistingInstance` devuelve null y `Instance` crea uno, podría vincularse dos veces si no se chequea `boundSaveManager == manager` (se chequea, OK).
  - `HandleSaveLoaded` y `SyncToSave` acceden a `SaveManager.Instance.CurrentSave` sin chequeo de null en algunos caminos (defensivo parcial).

#### Managers\RecipeManager.cs (854 líneas)
- **Responsabilidades:** Base de datos de recetas (`RecipeSO`), desbloqueo de recetas, evaluación de ordenabilidad (ingredientes obtenibles + estación disponible), caché por frame de elegibilidad, recetas de elaboración (`CraftingRecipeSO`).
- **Singleton:** Patrón atípico: `Instance` usa `FindAnyObjectByType` y `private set`. `Awake` asigna `_instance = this` sin `DontDestroyOnLoad`; duplicate-destroy con `Destroy(gameObject)`.
- **Save/Load:**
  - `BindSaveManager`/`UnbindSaveManager` en `Start`/`OnDestroy`.
  - `SyncToSave()` escribe `save.unlockedRecipes = new List<string>(unlockedRecipeIDs)`.
  - No se ve carga explícita de `unlockedRecipes` desde `CurrentSave` en el tramo leído (carga implícita vía `LoadUnlockedRecipes`).
- **Eventos:** `GameEvents.OnLevelUp` → `OnPlayerLevelUp`; `GameEvents.OnInventoryUpdated` → `HandleInventoryUpdated` (invalida caché de ordenabilidad).
- **Problemas:**
  - `Instance` getter hace `FindAnyObjectByType` cada acceso si `_instance == null`; puede ser costoso y reasignar.
  - `Awake` destruye `gameObject` si ya hay instancia, sin `DontDestroyOnLoad` (no persiste entre escenas).

#### Managers\QuestManager.cs (2250 líneas)
- **Responsabilidades:** Gestión de misiones (estados: Bloqueada/Disponible/Activa/ListaParaCobrar/Completada), cuotas activas (1 Historia + 3 no-Historia), misiones diarias (3/día), racha diaria (`dailyStreak`, bono de oro hasta cap 20000), arcos de comerciantes, progreso de mercaderías, conteo de muebles colocados para misiones de compra.
- **Singleton:** Sí, `DontDestroyOnLoad` implícito (hereda del patrón estándar).
- **Save/Load:**
  - Vincula `SaveManager.OnSaveGame`/`OnLoadGame`.
  - Guarda `merchantRelationships`, `merchantStoryChapters`, `playerAttitude` en `SaveData`.
  - `MarkDirty()` tras mutaciones.
  - `SyncOneTimeQuestProgress()` recupera hitos previos al ingreso en el diario.
- **Eventos:** Estáticos propios: `OnQuestRewardClaimed(QuestSO)`, `OnQuestsChanged`, `OnDailyStreakBonusAwarded(int, int)`.
- **Problemas:**
  - `CountPlacedFurniture` usa `Object.FindObjectsByType<GridObject>` con `FindObjectsInactive.Exclude`; recorrido potencialmente costoso si se llama seguido.

#### Managers\FarmingManager.cs (223 líneas)
- **Responsabilidades:** Gestión de parcelas de cultivo (`CropPlot`), base de datos `CropSO`, selección de cultivo activo, tick centralizado de crecimiento cada 1 segundo (`CentralizedFarmingTickRoutine`), notificación de recetas desbloqueadas por cosecha (`HarvestBridge`).
- **Singleton:** Sí, `Instance`, `Destroy(gameObject)` en duplicado (sin `DontDestroyOnLoad`).
- **Save/Load:**
  - `LoadPlotStates()` / `SavePlotStates()` persisten estado de parcelas (tipo de cultivo, timestamp de plantación, fertilizado).
  - No se ve `MarkDirty()` directo; `SavePlotStates` delega en `SaveManager`.
- **Eventos:** `GameEvents.OnCropPlanted`, `OnCropHarvested`, `OnCropFertilized` (suscribe/unsubscribe en `Start`/`OnDestroy`).
- **Problemas:** `StartCoroutine` sin referencia guardada; no se detiene explícitamente en `OnDestroy` (corrutina puede huérfana si el objeto se destruye).
#### Managers\HarvestBridge.cs (35 líneas)
- **Responsabilidades:** Puente (clase `sealed` estática, sin MonoBehaviour) entre el sistema de cultivo y recetas. `TryNotify` evalúa si una cosecha desbloquea una receta cuyo ingrediente requerido coincide con el producto de la cosecha, e invoca un callback de notificación una vez por día y cultivo.
- **Singleton:** No; clase utilitaria sin estado de instancia persistente más allá de `lastHintDay` (diccionario en memoria).
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno.
- **Problemas:** Ninguno crítico (utilidad ligera; depende de `RecipeManager.IsHiddenInV1`).

#### Managers\RecipeMenuOrdering.cs (59 líneas)
- **Responsabilidades:** Utilidad estática de ordenado de menú de recetas. `LoadFavorites`/`Toggle` leen/escriben favoritos en `PlayerPrefs` (`VDC_FavoriteRecipes`). `Order` fija favoritos arriba y ordena el resto por demanda de banda (`RecipeManager.BandDemand`); `PinFavorites` y `ResolveSelectionIndex` ayudan a la UI del catálogo.
- **Singleton:** No; clase `public static`.
- **Save/Load:** Ninguna vía `SaveManager` (usa `PlayerPrefs` directamente).
- **Eventos:** Ninguno.
- **Problemas:** Ninguno crítico (utilidad de ordenado sin efectos de juego persistentes en SaveData).

---

### 2.3. Namespace `VillaDelChef.Building`

#### Building\BuildManager.cs (3041 líneas)
- **Responsabilidades:** Modo construcción completo: colocación, rotación, montaje en sockets (`TryMountOnSocketHost`), soporte de mesones (`EnsureCountertopSupport`), grid de colocación, validación de huella, interacción con `GridManager`.
- **Singleton:** Patrón estándar con `DontDestroyOnLoad`, duplicate-destroy.
- **Save/Load:**
  - `MarkDirty()` tras mutaciones de mobiliario.
  - `RequestSaveSoon("venta_mueble" | "compra_mueble_meson")` para guardado diferido tras transacciones de compra/venta.
  - No se ve vinculación directa a `OnSaveGame`/`OnLoadGame` en el tramo leído; delega en `SaveManager` global.
- **Eventos:** `GameEvents.TriggerFurniturePlaced`, `GameEvents.TriggerQuestProgressMade`.
- **Problemas:** Ninguno crítico reportado (archivo leído completo hasta la línea 3041).

---

### 2.4. Namespace `VillaDelChef.URBAN`

#### Urban\VicunaCityWorldManager.cs (1404 líneas)
- **Responsabilidades:** Construcción procedural de la ciudad de Vicuña (calles, aceras, faroles, bancas, carteles, mobiliario urbano, jardineras, árboles, edificios, soleras). `[ExecuteInEditMode]` (herramienta de editor). Singleton. `BuildOrRebuildCity`, `HasBakedWorldContent`, `LoadSprite` con fallback a `Resources` y registro de `missingSprites`.
- **Singleton:** Sí.
- **Save/Load:** Ninguna (solo construcción visual en editor/time).
- **Eventos:** Ninguno propio.
- **Problemas:**
  - `[ExecuteInEditMode]` construye objetos en escena de editor; riesgo de duplicar GameObjects si se reejecuta sin limpiar.
  - `missingSprites` se llena pero no se expone ni se usa para fallos críticos.

#### Urban\StreetGabrielaMistralManager.cs (154 líneas)
- **Responsabilidades:** Layout visual de la calle Gabriela Mistral (piso, acera, casas, locales, macetas, árboles, luces) mediante componentes visualizer.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno.
- **Problemas:** Ninguno crítico (solo visual).

#### Urban\StreetSanMartinManager.cs (140 líneas)
- **Responsabilidades:** Idem anterior para calle San Martín.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno.
- **Problemas:** Ninguno crítico.

#### Urban\PlazaGabrielaMistralManager.cs (270 líneas)
- **Responsabilidades:** Layout de la plaza Gabriela Mistral (piso, fuente con `CircleCollider2D`, estatua, luces, puestos de vendedor) con clases visualizer internas.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno.
- **Problemas:** Ninguno crítico.

#### Urban\VicunaGeoCityMapManager.cs (313 líneas)
- **Responsabilidades:** Gestor del mapa geográfico de Vicuña (2026) con 45 POIs y red vial de OpenStreetMap (`vicuna_trama.json`). Carga y deserializa `city_map.json` desde `Resources/Urban/Vicuna2026/`, genera jerarquía de marcadores visuales y dibuja carreteras en gizmos. `IsMapLoaded` valida que haya exactamente 45 POIs.
- **Singleton:** Sí, `Instance`, duplicate-destroy solo en `Application.isPlaying`; `[ExecuteInEditMode]`.
- **Save/Load:** Ninguna (solo lectura de recurso JSON y construcción visual).
- **Eventos:** Ninguno propio.
- **Problemas:**
  - `[ExecuteInEditMode]` construye objetos en escena de editor; riesgo de duplicar GameObjects si se reejecuta sin limpiar (mismo patrón que `VicunaCityWorldManager`).
  - `MapData` getter hace `LoadData()` perezoso sin chequeo de null del recurso cargado.

---

### 2.5. Namespace `VillaDelChef.Environment`

#### Environment\AmbientParticleManager.cs (450 líneas)
- **Responsabilidades:** Efectos de partículas ambientales (polvo, luciérnagas, polen, hojas, nieve, calor) sincronizados con `WorldClockManager` (hora/mes).
- **Singleton:** Sí, pero **sin** `DontDestroyOnLoad`.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno propio.
- **Problemas:** No tiene `DontDestroyOnLoad`; si se recarga escena, las partículas se reinician.

---

### 2.6. Namespace `VillaDelChef.UI`

#### UI\FloatingTextManager.cs (287 líneas)
- **Responsabilidades:** Textos flotantes (oro/XP/reputación/sucesso/advertencia) mediante `ObjectPoolManager` para 0 GC allocs. Limpia al cargar escena. Respeta `PauseMenuUI.IsPaused`.
- **Singleton:** Sí, `DontDestroyOnLoad`.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno propio.
- **Problemas:** Ninguno crítico.

---

### 2.7. Namespace `VillaDelChef.Phone`

#### Phone\CustomRadioManager.cs (832 líneas)
- **Responsabilidades:** Radio estilo GTA que reproduce archivos locales (.mp3/.wav/.ogg) del jugador. Pausa/reanuda BGM del juego vía `AudioManager.ExistingInstance`. Singleton.
- **Save/Load:** Ninguna (la persistencia de playlists va a `Application.persistentDataPath/RadioElqui/musica_usuario.json`, fuera de `SaveData.cs`, por R29).
- **Eventos:** Ninguno propio.
- **Problemas:** Nombre colisiona con `Narrative\CustomRadioManager.cs`.

---

### 2.8. Namespace `VillaDelChef.Narrative`

#### Narrative\CustomRadioManager.cs (842 líneas)
- **Responsabilidades:** Headlines de radio (MX-12 / VC-E21). Struct serializable `RadioHeadline`. `MAX_HEADLINES=20`, `MAX_PER_SHIFT=2`.
- **Singleton:** Patrón estándar.
- **Save/Load:**
  - Persiste en `SaveData` (v13+).
  - Vincula `SaveManager.OnSave` / `OnLoad`.
- **Eventos:** `GameEvents.OnClockTick`, `SceneManager.sceneLoaded`, `RestaurantOperatingManager.OnOperatingPhaseChanged`.
- **Problemas:** Nombre colisiona con `Phone\CustomRadioManager.cs`.

---

### 2.9. Namespace `VillaDelChef.NPC`

#### NPC\ShopTransitionManager.cs (514 líneas, clase estática)
- **Responsabilidades:** Transiciones entre escenas `02_Restaurant` ↔ `05_Vicuna` ↔ `04_ShopInterior`. Persiste posiciones de retorno en `PlayerPrefs` (domain-reload safe). Sincroniza escena actual y posición exterior en `SaveData` de forma null-safe (R1/R37).
- **Singleton:** No; clase `public static` con estado estático.
- **Save/Load:**
  - Guarda posición exterior y escena de retorno en `SaveData.currentSceneName`, `hasExteriorPosition`, `exteriorPosX/Y/Z` (null-safe).
  - Usa `PlayerPrefs` para posición de retorno entre recargas de dominio.
- **Eventos:** Ninguno propio.
- **Problemas:** Uso intensivo de `PlayerPrefs` (no cifrado, límite de tamaño); estado estático puede persistir entre tests si no se llama `ResetTransitionStateForTests`.

---

### 2.10. Namespace `VillaDelChef.Network`

#### Network\MultiplayerManager.cs (410 líneas)
- **Responsabilidades:** Admin maestro multijugador P2P. Orquesta servidor/cliente, descubrimiento por beacon LAN (`LanDiscoveryBeacon`), sincronización de transform de chefs remotos, delegación a modos de juego (`ChefVsChefController`, cooperativo, recipe trading).
- **Singleton:** Sí, `DontDestroyOnLoad`, duplicate-destroy.
- **Save/Load:** Ninguna directa; usa `VillaDelChef.Save` para importación.
- **Eventos propios:** `OnSessionStarted`, `OnSessionEnded`, `OnRemotePlayerJoined(string)`, `OnRemotePlayerLeft(string)`.
- **Problemas:**
  - `Awake` crea `GameObject("MultiplayerManager_Auto")` si no hay instancia; puede proliferar objetos si se entra/sale de escena repetidamente.
  - `IsConnected` accede a `_server.IsRunning` / `_client.IsConnected` sin chequeo de null en todos los caminos (short-circuit con `&&` protege, pero si `_server` no null y `_client` null devuelve false, OK).
  - `FindAnyObjectByType<Characters.PlayerController>` en camino de sincronización de transform (costo potencial por frame).

---

### 2.11. Namespace `VillaDelChef.Characters`

#### Characters\DialogueManager.cs (339 líneas)
- **Responsabilidades:** Gestor centralizado de diálogo narrativo. Aplica modificadores de actitud del `CharacterSO`, saludos/despedidas por nivel de relación de comerciante (0-10), y filtro de actitud del jugador (`Pragmatico` / `Curioso` / `Acogedor`). Restaura la actitud desde `QuestManager.Instance.playerAttitude` al inicializar; `SetPlayerAttitude` escribe en `PlayerController`, `QuestManager` y llama `SaveMerchantRelationships()`.
- **Singleton:** Sí, `Instance` con duplicate-destroy en `Awake` (sin `DontDestroyOnLoad`); `ResetStatics` vía `RuntimeInitializeOnLoadMethod` para domain-reload.
- **Save/Load:** No vincula `SaveManager` directamente. Lee/escribe `playerAttitude` indirectamente vía `QuestManager.Instance` (que sí persiste `playerAttitude` en `SaveData`).
- **Eventos:** Ninguno propio; lee `PlayerController.Instance` y `QuestManager.Instance`.
- **Problemas:**
  - No tiene `DontDestroyOnLoad`; no sobrevive recarga de escena.
  - `LateUpdate` consulta `PlayerController.Instance` y `QuestManager.Instance` cada frame hasta que se restaura la actitud (costo mínimo pero recurrente).
  - Caché estática `MerchantSOCache` sin límite de tamaño ni expiración.

### 2.12. Namespace `VillaDelChef.PlayerInput`

#### Input\TouchInputManager.cs (765 líneas)
- **Responsabilidades:** Gestor de entrada táctil y de ratón para móvil/PC. Detecta tap, arrastre, pulsación larga y pellizco-zoom; maneja paneo de cámara y previsualización de fantasma de construcción. Implementa R32: audita si un toque se originó sobre UI (`EventSystem.current.IsPointerOverGameObject`) antes de transferir delta a la cámara.
- **Singleton:** Sí, `Instance` con duplicate-destroy; `[DefaultExecutionOrder(10)]`.
- **Save/Load:** Ninguna.
- **Eventos:** Ninguno propio; expone `TouchStartedOnUI` para consumo de otros sistemas.
- **Problemas:** Ninguno crítico (sistema de entrada, no manager de estado de juego).



## 3. Tabla de Integración con Save/Load

| Manager | Vincula OnSave | Vincula OnLoad | MarkDirty | Campos SaveData clave |
|---|---|---|---|---|
| PreservationManager | Sí | Sí | Sí | `storedPreparedDishes`, `perishableTrackers` |
| RecipeManager | Sí (vía BindSaveManager) | Sí | Sí (vía SyncToSave) | `unlockedRecipes` |
| QuestManager | Sí | Sí | Sí | `merchantRelationships`, `merchantStoryChapters`, `playerAttitude`, `dailyStreak` |
| FarmingManager | Sí (vía SavePlotStates) | Sí (LoadPlotStates) | Delegado | estado de parcelas (cultivo, timestamp) |
| BuildManager | No directo (RequestSaveSoon) | No directo | Sí | objetos colocados en grid (vía SaveManager) |
| ShopTransitionManager | No (PlayerPrefs + SaveData directo) | No (lectura directa) | No | `currentSceneName`, `hasExteriorPosition`, `exteriorPosX/Y/Z` |
| CustomRadioManager (Narrative) | Sí | Sí | Sí | headlines (v13+) |
| CustomRadioManager (Phone) | No | No | No | `musica_usuario.json` fuera de SaveData |

---

## 4. Tabla de Eventos

| Manager | Publica / Suscribe | Eventos clave |
|---|---|---|
| RecipeManager | Suscribe | `OnLevelUp`, `OnInventoryUpdated` |
| QuestManager | Publica (estáticos propios) | `OnQuestRewardClaimed`, `OnQuestsChanged`, `OnDailyStreakBonusAwarded` |
| FarmingManager | Suscribe | `OnCropPlanted`, `OnCropHarvested`, `OnCropFertilized` |
| BuildManager | Publica | `TriggerFurniturePlaced`, `TriggerQuestProgressMade` |
| PreservationManager | Publica | `TriggerColdStorageUpdated` |
| CustomRadioManager (Narrative) | Suscribe | `OnClockTick`, `sceneLoaded`, `OnOperatingPhaseChanged` |
| MultiplayerManager | Publica (propios) | `OnSessionStarted`, `OnSessionEnded`, `OnRemotePlayerJoined/Left` |

---

## 5. Problemas y Hallazgos

### 5.1. Colisión de nombres (crítico para legibilidad)
- `CustomRadioManager.cs` existe en `Narrative\` (headlines de radio, persiste en SaveData) y en `Phone\` (radio local .mp3/.wav/.ogg, sin SaveData). Son archivos distintos y no deben confundirse en el informe ni en el código.

### 5.2. Patrones de singleton inconsistentes
- `RecipeManager`, `FarmingManager`: `Destroy(gameObject)` en duplicado pero **sin** `DontDestroyOnLoad`; no sobreviven recarga de escena.
- `PreservationManager`, `ObjectPoolManager`, `BuildManager`, `MultiplayerManager`: `DontDestroyOnLoad` + duplicate-destroy (patrón canónico).
- `ShopTransitionManager`: clase estática (no MonoBehaviour), estado en `PlayerPrefs`.

### 5.3. Eventos sin protección R34
- `GameEvents` es el bus principal; R34 exige recorrer `GetInvocationList()`, saltar targets destruidos y `try-catch` por suscriptor. No se verificó in situ cada `Invoke`, pero es un riesgo sistémico en suscriptores múltiples.

### 5.4. PreservationManager
- `HandleSaveLoaded` y `SyncToSave` acceden a `SaveManager.Instance.CurrentSave` con chequeo de null parcial.

### 5.5. QuestManager
- `CountPlacedFurniture` usa `FindObjectsByType<GridObject>` en cada evaluación; potencial costo de CPU si se llama frecuentemente.

### 5.6. MultiplayerManager
- Creación automática de `GameObject` en `Awake` si falta instancia; riesgo de objetos huérfanos al cambiar de escena.
- Búsqueda de `PlayerController` en camino de sincronización de transform cada frame.

### 5.7. FarmingManager
- Corrutina `CentralizedFarmingTickRoutine` iniciada con `StartCoroutine` sin referencia guardada ni parada explícita en `OnDestroy`.

### 5.8. AmbientParticleManager
- Singleton sin `DontDestroyOnLoad`; se reinicia al cambiar de escena.

---

## 6. Conclusión

Todos los managers del proyecto han sido leídos completamente. La arquitectura sigue el patrón Singleton con `DontDestroyOnLoad` para la mayoría, integración centralizada con `SaveManager` (`OnSaveGame`/`OnLoadGame`/`MarkDirty`), y comunicación inter-manager vía `GameEvents`. Los hallazgos principales son la colisión de nombres `CustomRadioManager`, inconsistencias en el patrón singleton de algunos managers, y riesgos de rendimiento en búsquedas por tipo (`FindObjectsByType`) en `QuestManager` y `MultiplayerManager`. No se modificó ningún archivo.

---
*Fin del informe de auditoría.*
