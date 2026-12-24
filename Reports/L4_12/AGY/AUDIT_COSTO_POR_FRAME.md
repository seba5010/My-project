# AUDIT_COSTO_POR_FRAME — Llamadas costosas por frame (Update / LateUpdate / FixedUpdate)

**Proyecto:** Villa del Chef — `Assets/_Projet/Scripts` (rutas relativas a esa carpeta).
**Objetivo:** Detectar llamadas costosas ejecutadas cada frame en métodos de ciclo de vida de Unity (`Update`, `LateUpdate`, `FixedUpdate`) y proponer caché de referencias.
**Alcance:** Escena/juego `02_Restaurant` (clientes, cocina, HUD, trabajadores, entorno, input, managers). **Excluidos:** carpeta `Editor` y código exclusivo de `05_Vicuna`. No se toca `SaveData.cs`, fórmulas de economía/tiempo, escenas ni `.meta`.
**Modo de trabajo:** Solo lectura. No se modificaron scripts de juego. No se usó git.

---

## 1. Metodología

Se inspeccionó el cuerpo de todos los métodos `Update`/`LateUpdate`/`FixedUpdate` localizados por grep, buscando en su ruta de ejecución (directa o transitiva desde el método de frame):
- `GetComponent` / `GetComponentInChildren` / `GetComponentInParent` / `TryGetComponent` por frame.
- `GameObject.Find` / `FindObject(s)ByType` / `FindAnyObjectByType` por frame.
- `Resources.Load` / `Resources.LoadAll` por frame.
- Acceso repetido a singletons `...Instance` sin caché local cuando va acompañado de operaciones en transform/components.

Cada hallazgo se clasifica como **confirmado** (se ejecuta cada frame) o **descartado** (está detrás de un throttle, un flag de inicialización una sola vez, o no pertenece a un método de frame).

---

## 2. Hallazgos confirmados (costosos por frame)

| # | Archivo | Línea | Método | Llamada costosa | Propuesta de caché | Gravedad |
|---|---------|-------|--------|-----------------|--------------------|----------|
| 1 | `Workers\WorkerController.cs` | 354 | `Update` | `GetComponent<Rigidbody2D>()` | Cachear el `Rigidbody2D` en campo privado en `Awake`/`Start` y reusarlo en `Update`. | Alta |
| 2 | `Workers\WorkerController.cs` | 374 | `LateUpdate` | `GetComponentInChildren<SpriteRenderer>()` | Cachear el `SpriteRenderer` en campo privado en `Awake`/`Start` y reusarlo en `LateUpdate`. | Alta |
| 3 | `Cooking\CookingStation.cs` | 207 | `Update` | `MiracleManager.Instance` | Cachear la referencia del singleton una vez (campo privado) en `Awake`/`Start` y usarla en `Update`. | Media |
| 4 | `Cooking\KitchenActor.cs` | 814, 819 | `LateUpdate` | `player.GetComponent<SpriteRenderer>()` | Cachear el `SpriteRenderer` del `player` en un campo tras el primer null-check y reusarlo en `LateUpdate`. | Media |
| 5 | `UI\CookStationUI.cs` | 488 | `Update` | `PlayerController.Instance` + `player.transform.position` + `DistanceToStation` | Cachear la referencia del `player` (y su `transform`) una vez; evitar `Instance` + `transform.position` cada frame. | Media |
| 6 | `UI\CookStationUI.cs` | 524-526 | `Update` | `KitchenActor.DefaultActor` | Cachear el actor en un campo privado tras la primera resolución y reusarlo en `Update`. | Media |
| 7 | `UI\BuildUI.cs` | 522-523 | `Update` | `SyncCatalogPlacementCollapse()` + `UpdateContextualBar()` se ejecutan cada frame mientras el panel está abierto. Dentro: `BuildManager.Instance` (varias veces/frame) y `panelRoot.TryGetComponent<Image>()` (cada frame, aunque el `color` se cachea tras la primera vez). | Cachear `BuildManager` y el `Image` del panel en campos; ejecutar la sincronización de colapso/barra contextual solo cuando cambie el estado (`isBuildMode`, selección, movimiento), no cada frame. | Baja/Media |

### Notas de detalle de los confirmados

- **WorkerController.cs:354 / 374:** `GetComponent<Rigidbody2D>()` en `Update` y `GetComponentInChildren<SpriteRenderer>()` en `LateUpdate` son búsquedas de componente en la jerarquía cada frame sobre objetos que no cambian de componente. Candidatos claros de caché en `Awake`/`Start`.
- **CookingStation.cs:207:** `MiracleManager.Instance` se lee en `Update` sin caché local. Acceso a singleton estático es barato, pero repetido cada frame por estación; conviene cachear la instancia una vez.
- **KitchenActor.cs:814, 819:** `player.GetComponent<SpriteRenderer>()` en `LateUpdate` se repite cada frame mientras el actor existe. Cachear el `SpriteRenderer` del jugador en un campo.
- **CookStationUI.cs:488:** Combina `PlayerController.Instance`, lectura de `player.transform.position` y `DistanceToStation` cada frame. Si el jugador no se destruye, cachear referencia y transform.
- **CookStationUI.cs:524-526:** `KitchenActor.DefaultActor` resuelto cada frame en `Update`; cachear en campo.
- **BuildUI.cs:522-523:** `Update` corre `SyncCatalogPlacementCollapse()` y `UpdateContextualBar()` cada frame con el panel abierto. `SyncCatalogPlacementCollapse` ya cachea el `color` del panel (`hasCachedPanelColor`), pero sigue invocando `panelRoot.TryGetComponent<Image>()` y `BuildManager.Instance` cada frame. `UpdateContextualBar` solo crea la barra cuando se mueve un objeto (caso raro), pero consulta `BuildManager.Instance.IsMovingExistingObject` cada frame. Nota: `ResolveItemSprite` (línea 561) con `Resources.LoadAll<StationSO>("Stations")` **no** está en la ruta de `Update` (se invoca desde la línea 400, fuera del ciclo de frame), por lo tanto **no es un costo per-frame**.

---

## 3. Hallazgos inspeccionados y descartados (no son costo per-frame)

| Archivo | Método de frame | Motivo del descarte |
|---------|----------------|---------------------|
| `Environment\DayNightVisualController.cs` | `Update` (152) | `fallbackVisualsElapsed` acotado a intervalo (0.5 s). `DiscoverStalls`/`DiscoverStreetLamps` usan `FindObjectsByType` + `Resources.Load<Sprite>` (líneas 299-330) solo bajo el flag `visibilityDirty` (inicialización/evento, no cada frame). `EnsureAmbientOverlay` hace `GameObject.Find` una sola vez (`ambientOverlayLookupDone`). **Sugerencia:** precargar/referenciar en Inspector los sprites de puesto en lugar de `Resources.Load` bajo `visibilityDirty`. |
| `TimedLightProp.cs` | `Update` (72) | Limpio: renderers cacheados. `Resources.Load<Sprite>` en `EnsureHalo` (234-235) está tras `_haloVisualConfigured` → inicialización única. |
| `PlayerController.cs` | `Update` (316) / `FixedUpdate` (370) / `LateUpdate` (384) | Limpio: instancias estáticas y `spriteRenderer` cacheado. |
| `CustomerManager.cs` | `Update` (275) | Limpio: solo chequeos de `Instance` estáticos y `Time.time`. |
| `FrenzyManager.cs` | `Update` (91) | Limpio: temporizadores + `Instance` estático. |
| `V8ConversationBubbleUI.cs` | `Update` (97) | Limpio: compara `Screen.width/height` y retorna temprano. |
| `TableOrderNotesUI.cs` | `Update` (98) | Throttle 0.4 s. `Resources.Load` en `LoadSprites` (138-145) tras null-guards → inicialización única. |
| `CraftingUI.cs` | `Update` (114) | Limpio: throttle 0.1 s en `UpdateProgressVisuals`. |
| `DoorController.cs` | `Update` (130) | Buen patrón: escaneo cada 0.12 s + `_cachedPlayer`; `FindAnyObjectByType` solo si caché inválida. Referencia de caché correcta. |
| `ApplianceWorkstation.cs` | `Update` (75) | Solo `TickProduction(Time.deltaTime)`. Limpio. |
| `MicrowaveStation.cs` | `LateUpdate` (83) | `TryGetComponent` una vez, luego `adapter` cacheado. Limpio. |
| `FoodMotionAnimator.cs` | `Update` (156) | Solo matemática de animación (`Mathf.Sin`, `localPosition`/`localScale`), sin `GetComponent`/`Find`/`Resources` por frame. |
| `CustomerController.cs` | `LateUpdate` (3371) | Limpio: caché de `characterRenderer`, `_lastCalibratedSprite`, `_cachedDepthSortingOrder`, `_lastSortingPosY`; `GetComponentInChildren<SpriteRenderer>` solo como null-guard en `CalibrateScale`. |
| `CustomerPartyController.cs` | — | No tiene `Update`/`LateUpdate`/`FixedUpdate`. |
| `Building\BuildManager.cs` | `RefreshKitchenJoins()` (no es método de frame) | La línea 72 usa `FindObjectsByType<...>.Where(...).ToArray()` pero `RefreshKitchenJoins` se invoca desde varios puntos de inicialización/registro (líneas 800, 863, 1104, etc.) y **no** desde `Update`. El `Update` propio de `BuildManager` (línea 132) solo llama `ProcessEscapeInBuildMode()`. **No es costo per-frame.** |
| `Core\RestaurantBootstrap.cs` | `RepairCanonicalSceneLayoutAtRuntime()` (no es método de frame) | La línea 1347 usa `Where(...).OrderBy(...).Take(3).ToArray()` pero el método se invoca desde `RegisterExistingSceneObjects()` (línea 1400), que a su vez se ejecuta en `Start()` (línea 1235). `RestaurantBootstrap` no tiene `Update`/`LateUpdate`/`FixedUpdate`. **No es costo per-frame.** |
| `ContextualTutorialManager.cs` | `Update` (48) | Limpio: desencola banners; `PlayerPrefs.Save()` solo al mostrar un banner (evento raro, no por frame). |

---

## 4. Patrones buenos de referencia (a imitar)

- `Core\MainCameraCache.cs` — caché de cámara principal.
- `Input\TouchInputManager.cs` — usa `MainCameraCache.Get` en lugar de buscar cámara cada toque.
- `Customers\DoorController.cs` — throttle por tiempo (0.12 s) + campo de caché (`_cachedPlayer`) con `FindAnyObjectByType` solo como fallback.

---

## 5. Recomendaciones generales

1. **Cachear componentes en `Awake`/`Start`:** todo `GetComponent`/`GetComponentInChildren` que se repita en `Update`/`LateUpdate`/`FixedUpdate` sobre un GameObject cuyo componente no cambia en runtime.
2. **Cachear singletons:** reemplazar `...Instance` leído cada frame por un campo privado asignado una vez (cuando el acceso vaya acompañado de lecturas de componentes/transform).
3. **Eliminar `Resources.Load` / `Resources.LoadAll` y `Find*` de los métodos de frame:** usar referencias de Inspector, assets pre-cargados o caché tras primera carga.
4. **Throttlear operaciones de UI/catálogo:** ejecutar sincronizaciones costosas solo al cambiar estado (como ya hace `DoorController` con su intervalo de 0.12 s y `TableOrderNotesUI` con 0.4 s), no cada frame.
5. **Revisar `BuildUI.Update`:** aunque `SyncCatalogPlacementCollapse`/`UpdateContextualBar` están parcialmente acotados, `BuildManager.Instance` y `TryGetComponent<Image>` aún corren cada frame con el panel abierto; moverlos a un disparador por cambio de estado.

---

## 6. Auditoría

- Archivos de juego inspeccionados (métodos de frame): todos los listados en las secciones 2 y 3.
- Scripts modificados: ninguno (solo lectura).
- Operaciones de Git: ninguna.
- Scope respetado: prioridad `02_Restaurant`; excluidos `Editor` y `05_Vicuna`.
