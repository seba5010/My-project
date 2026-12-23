# REV_RENDIMIENTO_MOVIL — Revisión de código por frame (Android gama media)

**Fecha:** 2026-12-22
**Alcance editable:** `Assets/_Projet/Scripts/Workers/` y `Assets/_Projet/Scripts/Restaurant/`
**Alcance de solo reporte:** `Customers/`, `Cooking/`, `UI/`
**Unity:** NO ejecutado en esta sesión (lo corre el usuario después). Todo hallazgo es por inspección estática de código, sin mediciones en dispositivo.

---

## 1. Metodología

Búsquedas sobre las carpetas indicadas:

- Cuerpos por frame: `void (Update|LateUpdate|FixedUpdate)(` y corrutinas con `yield return null` / `while (true)`.
- Patrones costosos: `FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindAnyObjectByType`, `FindObjectsByType`, `GameObject.Find`.
- Otros: `GetComponent` repetido, `System.Linq`, `new List<`, concatenación/interpolación de strings, `Debug.Log`, `Time.deltaTime` fuera de `Update`.

Cada hallazgo se abrió en el archivo y se verificó en su contexto real (dentro o fuera de un camino por frame) antes de reportarlo o corregirlo. Las estimaciones de impacto son cualitativas y razonadas (GC / escaneo de escena / reconstrucción de UI), no mediciones de profiler.

---

## 2. Corregido (carpetas editables)

### 2.1. `Assets/_Projet/Scripts/Restaurant/DoorController.cs`

- **Hallazgo:** `DoorController.cs:143` (antes de la corrección), dentro de `Update` → `CheckProximityCharacters()` ejecutado cada 0.12 s:
  `FindAnyObjectByType<Characters.PlayerController>()` como fallback cuando `PlayerController.Instance` es nulo. `FindAnyObjectByType` recorre la escena completa y este sondeo corre ~8 veces por segundo por cada puerta.
- **Corrección aplicada:**
  - Nuevo campo `_cachedPlayer` (`DoorController.cs:128`).
  - `DoorController.cs:145-159`: si `Instance` es nulo se reutiliza el jugador cacheado; solo se vuelve a escanear si no hay caché o si el cacheado dejó de estar activo (mismos criterios que `FindAnyObjectByType`, que ignora inactivos). La comparación de nulo de Unity invalida la caché automáticamente si el jugador se destruye. Si `Instance` existe (caso normal), se sigue usando igual que antes.
- **Impacto:** evita el escaneo de escena repetido en el peor caso. Comportamiento, cadencia (0.12 s) y radio de proximidad intactos.

### 2.2. `Assets/_Projet/Scripts/Workers/WorkerController.cs`

- **Hallazgo:** `WorkerController.cs:334` (antes de la corrección), en `LateUpdate`:
  `if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();`
  Si el ayudante no tiene renderer (o se destruyó), `GetComponentInChildren` recorre toda la jerarquía del personaje **cada frame**.
- **Corrección aplicada:**
  - Nuevo campo `characterRendererLookupExhausted` (`WorkerController.cs:70`).
  - `WorkerController.cs:336-344`: la búsqueda se hace una vez; el flag solo queda fijado tras una búsqueda **fallida**. Si un renderer cacheado se destruye, la comparación de nulo de Unity reabre la búsqueda (el flag era `false` porque la búsqueda previa sí lo encontró). Si el renderer se asigna externamente al campo público, se usa de inmediato.
  - Verificado con `grep` que ningún código de runtime asigna `WorkerController.characterRenderer` (las asignaciones externas encontradas son de `NPCController`/`CustomerController`), y que `WorkerManager.CreateWorker` crea el `SpriteRenderer` antes que el `WorkerController`.
- **Impacto:** elimina la búsqueda de componentes por frame únicamente en el caso degradado (sin renderer). No cambia comportamiento normal.

> No se cambiaron firmas públicas en ninguna de las dos correcciones.

---

## 3. Hallazgos en carpetas editables NO corregidos (con motivo)

| Archivo:línea | Patrón | Impacto | Motivo para no corregir |
| --- | --- | --- | --- |
| `Workers/WorkerController.cs:1416` | `Object.FindObjectsByType<Table>()` dentro de `FindTableNeedingOrderTaking`, invocado desde `CheckForWork` cada 0.4 s por ayudante | **Medio** (escaneo de escena + array nuevo recurrentes) | Cachear mesas exige invalidar al colocar/retirar mesas en runtime (`BuildManager` no expone un registro completo). Cambiar a `FindObjectsSortMode.None` podría alterar el orden y qué mesa se elige. Se deja como recomendación para revisión con tests. |
| `Workers/WorkerController.cs:884-885, 921` | `new List<...>` por llamada a `CollectWaitingRecipes` (cada 0.4 s) | **Medio-bajo** (GC) | Es seguro reutilizar buffers (verificado: los 3 llamadores no retienen las listas), pero es una refactorización fuera del criterio estricto "por frame". Anotado como mejora recomendada. |
| `Workers/WorkerController.cs:1362` | `FindObjectsByType<WorkerController>()` en `NotifyPlayerAttending` | **Bajo** (evento por interacción del jugador, no por frame) | No es un camino por frame. |
| `Restaurant/TableNumberDisplay.cs:37-46` | `Update` por mesa consultando `table.HasPendingOrderToTake` (recorre miembros de la party) | **Bajo** (4+ mesas × pocos miembros) | Ya es cambio-dirigido: solo refresca cuando cambia el estado o el número. Limitar el sondeo cambiaría la latencia visual. |
| `Restaurant/ServiceCartFunction.cs:84-100` | `ServiceRoutine`: `yield return null` durante 30 s, solo aritmética de timer; marcadores cada 0.5 s | **Bajo** (sin alloc por frame) | Ya es liviano. |
| `Restaurant/PlantWateringFunction.cs:106-118` | `SwayRoutine`: `yield return null` durante la animación de balanceo (~0.6 s) | **Bajo** (solo `Quaternion.Euler`) | Ya es liviano y acotado a la interacción. |

---

## 4. Hallazgos fuera de alcance (solo reporte, sin editar)

### 4.1. `Assets/_Projet/Scripts/Customers/`

- **`CustomerController.cs:362`** (`Update` → `TrackMusicEnjoyment`) + **`CustomerController.cs:429-432`**:
  cada frame por cliente sentado se llama `MusicTasteTipPolicy.IsRadioPlaybackEffective` y `CountListeningSeconds`, que llega a `IsGenreCompatible` (`Economy/MusicTasteTipPolicy.cs:134-162`) y `NormalizeGenre` (`MusicTasteTipPolicy.cs:164-175`). `NormalizeGenre` construye `StringBuilder`, `ToLowerInvariant()`, `Normalize(FormD)`, `Split` y `string.Join` **por género y por preferencia, cada frame** (hasta cumplir 8 s de escucha).
  **Impacto estimado: Alto (GC por frame en ráfaga).** Recomendación: normalizar/cachear géneros cuando cambie la pista o las preferencias, no por frame.
- **`CustomerController.cs:3019-3048`** (`LateUpdate`): ejemplo positivo ya optimizado (sorting cacheado por estado/posición). Sin acción.

### 4.2. `Assets/_Projet/Scripts/Cooking/`

- **`CookingStation.cs:202`** (`Update`): `cookingFX.GetComponent<SpriteRenderer>()` cada frame mientras el FX de cocción está activo.
  **Impacto: Medio-bajo.** Recomendación: cachear el `SpriteRenderer` al activar el FX.
- **`MicrowaveStation.cs:51`** (`LateUpdate`): `GetComponent<ApplianceWorkstation>()` cada frame.
  **Impacto: Medio-bajo.** Recomendación: cachearlo en `Awake`/`OnEnable`.
- **`KitchenActor.cs:723-737`** (`LateUpdate`): llamada por frame a `ShowTool` (con early-out, pero resolviendo `KitchenEquipment.ToolSprite`/`Find` cada frame) y lectura de `station.DisplayRecipe`/`PreparationStep`; `playerSpriteRenderer` ya está cacheado. **Impacto: Bajo.**
- **`FoodMotionAnimator.cs:153-184`** (`Update`): matemática de transform por objeto de comida; sin allocs detectadas. **Impacto: Bajo** (se escala con la cantidad de platos animados).
- **`ApplianceWorkstation.cs:74-81`**: `TickProduction` es aritmética simple. Sin acción.

### 4.3. `Assets/_Projet/Scripts/UI/`

- **`HUDController.cs:301` → `HUDController.cs:536`** (`Update`): hasta enlazar `RestaurantOperatingManager` se ejecuta `FindAnyObjectByType<RestaurantOperatingManager>(FindObjectsInactive.Include)` **cada frame**. Si el manager existe, se enlaza una vez; si no, el escaneo con inactivos es caro.
  **Impacto: Alto mientras está sin enlazar.** Recomendación: reintentar solo en `sceneLoaded` o con temporizador.
- **`OrderBoardUI.cs:152-156`** (`Update` con panel abierto): `RefreshAllCards` (`OrderBoardUI.cs:420-429` → `OrderCardUI.RefreshTimer:80-92`, que escribe `stateText`/`patienceTimeText` en `OrderCardUI.cs:146,164`) y `RefreshAllWorkerCards` (`OrderBoardUI.cs:548-556` → `WorkerCardUI.RefreshDisplay:702-729`, con strings interpolados y `UIFontHelper.ApplyCozyStyle` por tarjeta) **cada frame**.
  **Impacto: Alto (UI dirty + allocs por frame mientras la pizarra está abierta).** Recomendación: refrescar por evento/cada 0.25-0.5 s.
- **`RadioElquiTimelineView.cs:31`** (`Update` → `Refresh:33-47`): asigna `Text.text` (`FormatTime` alloca string) y `Slider.SetValueWithoutNotify` cada frame mientras la vista de música está abierta.
  **Impacto: Medio-alto.** Recomendación: solo refrescar si cambió el segundo mostrado o durante el arrastre.
- **`CookStationUI.cs:427-428`** (`Update` con panel de cocina abierto): interpolación `$"{actor.Role} seleccionado · {actor.Status}"` y asignación a dos `Text` cada frame.
  **Impacto: Medio.** Recomendación: guardar el último string y solo asignar si cambió.
- **`DaySummaryUI.cs:92-97`** (`Update`): `TryAutoBindOperatingManager` por frame cuando no hay manager → `FindAnyObjectByType<RestaurantOperatingManager>(FindObjectsInactive.Include)` (`DaySummaryUI.cs:484`).
  **Impacto: Medio-alto mientras está sin enlazar.** Mismo remedio que HUDController.
- **`KitchenStationView.cs:122-147`** (`LateUpdate` visible): `root.GetComponent<Canvas>()` en `:132` cada frame, además de todo el cálculo de escala/clamp por frame.
  **Impacto: Medio-bajo.** Recomendación: cachear el `Canvas`.
- **`RecipeMasteryUI.cs:103-108`** (`LateUpdate` con modal abierto): `EnsureCanvasIntegrity()` (con `GetComponent<Canvas>` y posible `Destroy`) + `AdaptToScreen` cada frame.
  **Impacto: Medio-bajo.** Recomendación: solo al abrir o al cambiar resolución.
- **`TutorialTargetIndicator.cs:257-258`** (`Update`): cada 0.25 s `RefreshServiceTarget`/`RefreshPhoneTarget`; `RefreshServiceTarget` ejecuta `FindObjectsByType<Table>()` (`:140`), `FindObjectsByType<CropPlot>` (`:381`) y `FindObjectsByType<CookingStation>` (`:397`).
  **Impacto: Medio** (escaneos de escena repetidos durante tutoriales). Recomendación: cachear por paso de tutorial.
- **`AmbientCharacterSpawner.cs:366`** (`LateUpdate` → `RefreshPresentation:368-399`): cada frame `GetComponent<CanvasGroup>()` por actor (`:387`) y `List.Sort` con lambda (`:392`) en el menú principal.
  **Impacto: Medio (solo menú principal).** Recomendación: mover a cambios de layout/ventana.
- **`TableOrderNotesUI.cs:84-91`**: está limitado a 0.4 s, pero `RefreshNotes` (`:248`) destruye y recrea los ítems (`Destroy` en `:255`) y ejecuta `FindObjectsByType<Table>()` (`:263`) en cada tick.
  **Impacto: Medio (churn de UI cada 0.4 s mientras está visible).** Recomendación: actualizar en sitio en vez de reconstruir.
- **`PhoneUIController.cs:504-536`** (`Update`): comparaciones de safe area (baratas) y `RefreshClockDisplay()` cada frame mientras el teléfono está abierto (costo de asignación de texto, ya documentado en comentario del código).
  **Impacto: Medio-bajo.** Recomendación: refrescar el reloj solo cuando cambie el minuto.
- **`FrenzyUI.cs:287-316`** (`Update`): `EnsureUIHierarchy` si faltan roots y escritura de `fillAmount` durante el frenesí. **Impacto: Bajo** (la propiedad de `Image` solo marca dirty si cambia).
- **`PauseMenuUI.cs:115-123`**, **`BuildUI.cs:457-459`**, **`SafeAreaFitter.cs:19-25`**, **`SafeAreaController.cs:31-40`**: sondeo por frame barato (comparaciones/set activo). **Impacto: Bajo.** Sin acción requerida.
- **`VendorUI.cs:452`, `CraftingUI.cs:114`, `MiracleHUDButton.cs:82`, `AlbumUI.cs:57`, `CropSelectionUI.cs:82`, `TutorialUI.cs:76`, `RecipeMasteryUI.cs:94`, `ServiceRecoveryPresenter.cs:104`, `StoryCampaignUI.cs:243`, `StoryDetailUI.cs:80`, `PhoneUIController.cs:750`** (`LateUpdate` con flag): throttled, event-gated o baratos. Sin acción.

---

## 5. Falsos positivos verificados (no se cambiaron)

- `Workers/WorkerController.cs:316` (`Update`): `if (navigationBody == null) navigationBody = GetComponent<Rigidbody2D>();`. `Awake` llama a `EnsureNavigationPhysics()`, que **garantiza** un `Rigidbody2D`; por tanto `navigationBody` nunca es nulo en `Update`. No es un `GetComponent` por frame real.
- `Restaurant/DoorController.cs:247-250` (`IsCharacter`): `GetComponentInParent` solo corre en `OnTriggerEnter2D/Exit2D`, no por frame.
- `Restaurant/Table.cs:1809,1835` y `TableNumberingService.cs:75,120`: `FindObjectsByType<Table>()` solo en guardado/carga/registro, no por frame.
- `Restaurant/ExpansionRoomController.cs:128-134`: reconstrucción de colliders al desbloquear una habitación, no por frame.
- `Workers/WorkerSupplyMonitor.cs:39`: `FindAnyObjectByType` dentro de `[RuntimeInitializeOnLoadMethod]`, una vez por carga de escena.
- `UI/RestaurantHUDPresentation.cs:101-108` (`LateUpdate`): ya está condicionado a cambios de pantalla/safe area/escala.
- `UI/MainMenu/MainMenuJuiceController.cs` `FindAnyObjectByType`/`GameObject.Find` (`:109,114,120`): viven en `FindReferencesIfMissing`, no en su `Update`.

---

## 6. Pendientes / recomendaciones priorizadas

1. **Alto:** cachear la normalización de géneros musicales en `CustomerController.Update` (Customers).
2. **Alto:** throttle del `FindAnyObjectByType` en `HUDController.Update` y `DaySummaryUI.Update` hasta enlazar el manager (UI).
3. **Alto:** dejar de refrescar tarjetas cada frame en `OrderBoardUI.Update` mientras la pizarra está abierta (UI).
4. **Medio:** `FindObjectsByType<Table>()` recurrente en `WorkerController.FindTableNeedingOrderTaking` (0.4 s) y en `TutorialTargetIndicator.RefreshServiceTarget` (0.25 s).
5. **Medio:** cachear `SpriteRenderer` en `CookingStation.Update` y `ApplianceWorkstation` en `MicrowaveStation.LateUpdate`.
6. **Medio:** `RadioElquiTimelineView.Update`, `CookStationUI.Update` y `KitchenStationView.LateUpdate`: evitar escrituras de UI y `GetComponent` por frame.
7. **Bajo:** reutilizar buffers en `WorkerController.CollectWaitingRecipes` (ver §3).

## 7. Verificación pendiente

- Ejecutar en Unity los tests EditMode existentes (no se ejecutó Unity en esta sesión) para confirmar que las dos correcciones compilan y no rompen suites.
- Prueba manual en Android de gama media: puertas del restaurante y comportamiento/orden de dibujo del ayudante (los dos archivos tocados).

---

## FIX_RENDIMIENTO_UI

Corrección de los hallazgos de la §4.3 limitada a los 5 archivos autorizados. Sin cambios de firmas públicas, sin tocar comportamiento visible ni tiempos de juego. Unity no se ejecutó en esta sesión.

- `UI/HUDController.cs:40` y `UI/HUDController.cs:301-315`: nuevo campo `_operatingManagerRetry`. El sondeo de `RestaurantOperatingManager` en `Update` ahora se reintenta como máximo cada 1 s (`Time.unscaledDeltaTime`) y se detiene en cuanto `_operatingManagerBound` queda en true. Antes se ejecutaba `FindAnyObjectByType(..., FindObjectsInactive.Include)` en cada frame mientras no hubiera manager.
- `UI/DaySummaryUI.cs:48` y `UI/DaySummaryUI.cs:93-105`: nuevo campo `operatingManagerRetry` con el mismo throttling de 1 s para `TryAutoBindOperatingManager` en `Update`. `OnEnable`/`Start` siguen intentando el enlace inmediato; solo se acota el reintento por frame.
- `UI/OrderBoardUI.cs:73-74` y `UI/OrderBoardUI.cs:156-170`: nuevo intervalo constante `CardRefreshInterval = 0.25f` y `_cardRefreshTimer`. `RefreshAllCards` + `RefreshAllWorkerCards` ya no corren en cada frame con la pizarra abierta: se ejecutan 4 veces por segundo (suficiente para que la paciencia visible no se vea congelada) y el temporizador se reinicia a 0 al cerrar (`:169`) y al abrir (`:307`), de modo que el primer refresco tras abrir es inmediato. Los métodos `RefreshAllCards`/`RefreshAllWorkerCards`/`RebuildOrderList` conservan nombre y comportamiento (usados por `PapaTeOrdenesFixEditModeTests`).
- `UI/RadioElquiTimelineView.cs:21-23` y `UI/RadioElquiTimelineView.cs:36-60`: `Refresh` ahora compara el segundo entero mostrado (`lastElapsedSecond`, `lastDurationSecond`) y el estado de disponibilidad (`lastReady`) antes de asignar `Text.text`; `FormatTime` solo se invoca cuando el texto realmente cambia. La barra (`Slider.SetValueWithoutNotify`) se sigue actualizando cada frame para mantener el movimiento fluido y el arrastre actualiza la etiqueta al cambiar de segundo.
- `UI/KitchenStationView.cs:37,61-62` y `UI/KitchenStationView.cs:134-135`: el `Canvas` del globo de estación se cachea en `rootCanvas` al construirlo en `Build()`; `LateUpdate` ya no ejecuta `root.GetComponent<Canvas>()` cada frame (solo como fallback si el caché fuera nulo).

---

## FIX_RENDIMIENTO_MESAS

Corrección del hallazgo de la §3 (`Workers/WorkerController.cs:1416`, escaneo de escena cada 0.4 s por ayudante) limitada a los 2 archivos autorizados (`Workers/WorkerController.cs` y `Restaurant/Table.cs`). Sin cambios de firmas públicas, sin tocar `DeliveryCounter` ni `CustomerController`, sin modificar `SaveData` ni fórmulas de precios/tiempos. Unity no se ejecutó en esta sesión.

- `Restaurant/Table.cs:480-587`: nuevo registro estático `activeTables` (`List<Table>`) con la propiedad pública `ActiveTables` (`:495-503`). Se agrega en `OnEnable` (`:579-582`, sin duplicados vía `RegisterActiveTable:505-521`), se quita en `OnDisable` (`:584-587`) y en `OnDestroy` (`:2036-2043`, `UnregisterActiveTable:523-533`). `PruneActiveTables:535-545` descarta entradas destruidas o desactivadas. `ResetActiveTableRegistry:559-565` (`RuntimeInitializeOnLoadMethod`/`SubsystemRegistration`) limpia el registro al iniciar la partida y engancha `HandleSceneUnloaded:567-577`, que elimina las mesas de la escena descargada. Si el registro está vacío (EditMode, donde `OnEnable` puede no correr), `QuerySceneTablesFallback:547-557` usa `FindObjectsByType<Table>()` como respaldo.
- `Workers/WorkerController.cs:1424-1438`: `FindTableNeedingOrderTaking` ya no ejecuta `Object.FindObjectsByType<Table>()` en cada tick de `WorkerThinkRoutine` (0.4 s); recorre `Table.ActiveTables`. Es el único `FindObjectsByType<Table>` del archivo.
- Colocar/mover/vender mesas: el registro es de solo lectura para los consumidores y sigue el ciclo de vida Unity del componente, por lo que una mesa nueva se registra al activarse y una vendida/retirada se desregistra al desactivarse o destruirse. No se modificó `BuildManager`.
- Pruebas: `grep` sobre `Assets/_Projet/Scripts/Core/Editor/` no encontró pruebas que invoquen `FindTableNeedingOrderTaking` ni que dependan del orden de `FindObjectsByType<Table>` en el ayudante. Las suites EditMode que crean mesas con `AddComponent<Table>()` quedan cubiertas por el respaldo si `OnEnable` no corre en EditMode.
- Sitios revisados y no cambiados en `WorkerController.cs`: `HasMoreUrgentOrder:650-678`, `CollectWaitingRecipes:890-950`, `FindMatchingOrderAndDish:1002-1053` y `FindDirtyTable:1055-1069` ya enumeran `BuildManager.Instance.activeFurniture` (lista mantenida, sin escaneo de escena), por lo que no tienen el costo del hallazgo; se dejaron intactos para no alterar el orden de selección. `NotifyPlayerAttending:1368-1378` usa `FindObjectsByType<WorkerController>()` pero es por interacción, no por frame.
- Pendiente de verificación en Unity: compilar y correr suites EditMode/PlayMode; prueba manual de colocar, mover y vender mesas mientras un ayudante busca comandas.

---

## REND_COCINA

Revisión del 2026-12-22 sobre el código actual. Las líneas corresponden a esta revisión dentro de `Assets/_Projet/Scripts/`. No se ejecutó Unity ni se midió el rendimiento en dispositivo.

### Correcciones

- `Cooking/CookingStation.cs:47,135,203-205` conserva el renderer del efecto y vuelve a buscarlo si se destruye o cambia el objeto de efecto. `Cooking/MicrowaveStation.cs:34-38,53` conserva el adaptador obtenido en Awake y admite resolución tardía.
- `Cooking/KitchenEquipment.cs:34-40,49-54,67`, `Cooking/CookingStation.cs:55` y `Cooking/ApplianceWorkstation.cs:50,242-243` reutilizan listas predeterminadas de solo lectura para contar pasos y mostrar utensilios. La API mutable sigue intacta. La búsqueda evita la captura de un predicado y se regenera una vista previa destruida.
- `Cooking/KitchenActor.cs:24-40,70,447-460,514-525,696-715` reutiliza el actor del jugador, rol, mensaje de preparación y definición de utensilio. Sigue consultando el ID y la orientación para reaccionar a cambios. En una estación colocada, comprobar el perímetro ortogonal transitable evita construir una ruta vacía en cada fotograma. Se conserva FindPath para los demás casos.
- `Managers/MiracleManager.cs:263-265` evita ToLowerInvariant con las claves ya normalizadas de cocción, paciencia y movimiento. Se mantienen la normalización de otras entradas y los cálculos de multiplicadores y tiempos.
- `UI/CookStationUI.cs:135-136,431-441,457-463,478-485` reutiliza Canvas, escalador y botón enfocado. Formatea la selección al cambiar rol o estado y sincroniza ambos textos. `UI/KitchenStationView.cs:149-150,201-231,236-273` reutiliza el rol, el RectTransform y los textos de ingredientes, pasos, destino y segundos. El puntero y el progreso siguen animados cada fotograma.
- `UI/PhoneUIController.cs:562-580,610-626` formatea hora, monedas y estrellas al cambiar sus valores, con actualización inmediata por llamada directa, minuto, saldo o reputación. `UI/RecipeMasteryUI.cs:103-113,125-128,171-186` reutiliza el Canvas y comprueba jerarquía, modo, escala y área segura. Se mantienen las comprobaciones explícitas al abrir.
- `UI/MainMenu/AmbientCharacterActor.cs:35-43` y `UI/MainMenu/AmbientCharacterSpawner.cs:331,387-418` reutilizan CanvasGroup, ordenan si se invierte la profundidad y evitan escrituras idénticas de alfa e índice. Se sigue comprobando visibilidad durante el movimiento.
- `UI/TutorialTargetIndicator.cs:109,141-146,234-263` y `UI/TableOrderNotesUI.cs:260-336,359-370,478-513,575-606` usan Table.ActiveTables para detectar cambios. Se conserva el orden de la consulta original para empates y fichas visibles, renovando la consulta al cambiar el registro o quedar inválida una mesa. En EditMode se consulta directamente y un registro vacío conserva su respaldo. El tutorial reutiliza el botón de tienda y el búfer de búsqueda. Las notas cuentan todos los pedidos, reutilizan hasta cinco fichas y actualizan destino del clic, estado, icono y paciencia. Se mantienen los intervalos de 0,25 s y 0,4 s y la creación directa de fichas en EditMode.
- `UI/FrenzyUI.cs:287-305` evita buscar una jerarquía ausente cada fotograma mientras no hay frenesí. Mantiene la inicialización en Start, por evento y la recuperación durante el frenesí.
- `Managers/ExpansionManager.cs:320` se calificó únicamente UnityEngine.Object para resolver CS0104 surgido durante la recompilación concurrente.

### Descartados o ya resueltos

- `Customers/CustomerController.cs:426-449,3039-3068` ya compara género y preferencias antes de normalizar y condiciona el orden de dibujo a cambios. `Economy/MusicTasteTipPolicy.cs:45-57` solo lee la reproducción y el género en ese recorrido.
- `Cooking/FoodMotionAnimator.cs:153-184` y `Cooking/ApplianceWorkstation.cs:74-81` mantienen animación y avance aritmético. No se encontró LINQ ni Debug.Log incondicional por fotograma en los recorridos señalados.
- `UI/HUDController.cs:294-305`, `UI/DaySummaryUI.cs:93-104`, `UI/OrderBoardUI.cs:156-170`, `UI/RadioElquiTimelineView.cs:37-65` y `UI/KitchenStationView.cs:68,155` ya tenían reintento limitado, refresco periódico, comparación de segundos o Canvas cacheado.
- `UI/TutorialTargetIndicator.cs:369,392,408` busca cultivos y estaciones al cambiar de paso. Esas búsquedas quedan fuera del sondeo de servicio. `UI/MainMenu/MainMenuJuiceController.cs:64,104,140` busca referencias durante la inicialización.
- `UI/BuildUI.cs:457`, `AlbumUI.cs:57`, `CropSelectionUI.cs:82`, `TutorialUI.cs:76`, `RecipeMasteryUI.cs:94`, `RestaurantHUDPresentation.cs:101` y `PhoneUIController.cs:763` dependen del estado, entrada o cambios de layout. `VendorUI.cs:452`, `CraftingUI.cs:114` y `MiracleHUDButton.cs:82` ya limitan frecuencia. `ServiceRecoveryPresenter.cs:104`, `StoryCampaignUI.cs:243` y `StoryDetailUI.cs:80` animan transiciones. Se excluyeron los cuatro archivos reservados por el usuario.

### Verificación

Roslyn de .NET SDK 10.0.401, respuestas y logs en `Temp/RendCocina/`. Juego con 386 fuentes, 0 errores y 79 advertencias. Editor y pruebas con 344 fuentes, 0 errores y 0 advertencias, referenciando el juego recién compilado. Comparación independiente del predicado de perímetro contra la enumeración de lados para 18.496 combinaciones de huella, posición y transitabilidad, sin diferencias. Las pruebas EditMode se compilaron pero no se ejecutaron. Quedan sin validar en Unity el orden entre mesas empatadas, la reutilización visual y el coste real en móvil.
