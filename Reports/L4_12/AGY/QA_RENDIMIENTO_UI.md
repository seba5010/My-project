# QA_RENDIMIENTO_UI

Fecha: 2026-12-23
Ámbito: `Assets/_Projet/Scripts/UI`, `Assets/_Projet/Scripts/Phone`, `Assets/_Projet/Scripts/Managers`
Tarea: buscar en `Update`, `LateUpdate` y corrutinas por frame llamadas a `FindObjectOfType`, `GameObject.Find`, `Resources.Load`, `GetComponent` repetido, `string.Format`/concatenación para textos reasignados cada frame, `new List`/LINQ por frame y `Canvas.ForceUpdateCanvases`/`LayoutRebuilder` por frame.

> Reglas respetadas: sin ejecutar Unity, sin git, sin borrar archivos. No se tocaron `SaveManager`, `AudioManager`, `PauseMenuUI`, `EscapeRouter`, `StoryCampaignUI`, `RecipeMasteryManager`, `PrologueController` ni `MainMenuController`.

## Método

1. Se localizaron todos los `Update`/`LateUpdate` de las tres carpetas (54 en UI, 3 en Phone, 9 en Managers) y todos los bucles `while (true)` / `yield return null` de corrutinas.
2. Cada hallazgo de los patrones objetivo se leyó en su contexto para verificar si corría por frame o era inicialización puntual (evento, apertura de panel, `Start`/`Awake`, reintento ya limitado por temporizador).
3. Solo se corrigieron casos verificados, claros y sin cambio de comportamiento.

## Correcciones aplicadas (4)

### 1. `UI/Multiplayer/MultiplayerLobbyUI.cs` — `GetComponentInParent<Canvas>()` por frame
`LateUpdate` llama `AdaptToScreen(false)` cada frame con el lobby abierto y este resolvía el Canvas con `windowTransform.GetComponentInParent<Canvas>()` en cada llamada, antes del early-return por caché de pantalla.
**Cambio:** campo `_cachedCanvas`; el Canvas se resuelve una sola vez (mismo patrón que `StaffMenuUI`, que ya lo tenía cacheado). La escala raíz se sigue leyendo por frame para detectar cambios de resolución.
**Comportamiento:** idéntico; el Canvas del lobby se construye una vez y no se reparenta.

### 2. `Managers/MiracleManager.cs` — `new List<string>` por frame en `Update`
`Update` → `AdvanceCooldowns(Time.deltaTime)` y, mientras hubiera al menos un cooldown activo, asignaba `new List<string>(miracleCooldowns.Keys)` en cada frame.
**Cambio:** buffer reutilizable `cooldownKeysBuffer` (`Clear()` + `AddRange`) para iterar claves sin mutar el diccionario.
**Comportamiento:** idéntico (misma iteración sobre una copia de claves), validado contra `MiracleIntegrationEditModeTests.MiracleManager_AdvanceCooldowns_DoesNotThrowCollectionModifiedException` y `MiracleCycleEditModeTests`.

### 3. `Managers/SeasonManager.cs` — re-evaluación y listas nuevas por frame en `Update`
`Update` → `CheckEventTransitions()` → `UpdateActiveEvents()` corría cada frame: `SeasonSO.GetActiveEvents(...)` asigna una `List<SeasonalEvent>` nueva, más otra lista `endedEvents`, comparaciones linea­les y `SetParentSeason` por evento, aunque nada hubiera cambiado.
**Cambio:** memoización por `(currentSeason, dayOfPlaythrough, hour)` con tres campos `_lastEvaluated*`. Los eventos solo dependen de esos valores (`SeasonalEvent.IsActive` usa día/hora/estación), así que se omite el recálculo cuando no cambian.
**Comportamiento:** idéntico. También se unificó el cálculo de `hour` (antes se repetía la expresión dos veces en la misma llamada). Las llamadas desde `InitializeSeason` y `ChangeSeason` siguen evaluando al primer cambio (los campos arrancan en `int.MinValue`).

### 4. `UI/TutorialUI.cs` — arreglo de candidatos asignado por frame
`Update` → `RelocateIfOverlappingTarget()` (con el panel de tutorial visible) creaba cada frame el arreglo `(float anchorY, float posY)[] candidates = {...}`.
**Cambio:** el arreglo pasa a `static readonly` (`OverlapCandidates`); el resto del método es igual.
**Comportamiento:** idéntico (el arreglo era de solo lectura local).

## Verificados y descartados (falsos positivos, sin cambio)

| Archivo | Patrón | Verificación |
| :--- | :--- | :--- |
| `UI/RadioElquiTimelineView.cs` | `string.Format` en `Update` | Ya protegido: solo formatea cuando cambia el segundo mostrado o la disponibilidad (`lastElapsedSecond` / `lastDurationSecond`). |
| `UI/CookStationUI.cs` | `Update`/`LateUpdate` | `FitToSafeArea` cacheado; el texto del actor solo se reconstruye si cambió rol/estado y se asigna si difiere. La navegación de foco por frame es interacción, no reasignación ciega. |
| `UI/KitchenStationView.cs` | `LateUpdate` | `GetComponent<IProductionFeedback>` solo tras 1 s si la estación desapareció; el clamp de posición está cacheado. Las etiquetas de texto usan cadenas ya cacheadas (el setter de `Text` compara antes de marcar dirty). |
| `UI/TableOrderNotesUI.cs` | `RefreshNotes` | Se ejecuta cada 0,4 s (temporizador), no por frame. |
| `UI/OrderBoardUI.cs` | refresco de tarjetas | Cada 0,25 s por temporizador; `LayoutRebuilder` solo en la construcción de contenido, no en `Update`. |
| `UI/HUDController.cs` | `Update`/`LateUpdate` | Reintento de `RestaurantOperatingManager` limitado a 1 vez por segundo; `LateUpdate` de almacén con caché de safe area/tamaño/rect. El escaneo de selección de modales solo ocurre con modal abierto y selección inválida. |
| `UI/DaySummaryUI.cs` / `HUDController.cs` | reintento de binding | Ya limitados a 1 s mientras el manager no existe. |
| `UI/SafeAreaFitter.cs` / `UI/SafeAreaController.cs` | `Update` | Solo aplican cuando cambia safe area, tamaño de pantalla u orientación (comparación con caché). |
| `UI/StaffMenuUI.cs` | `LateUpdate` | Canvas cacheado y clamp protegido por comparación de escala, safe area y tamaño; el menú ya documenta el cacheo. |
| `UI/RestaurantHUDPresentation.cs` | `LateUpdate` | `ApplyLayout` solo si cambian safe area, pantalla, escala o reserva de pausa. |
| `UI/PhoneUIController.cs` | `Update`/`LateUpdate` | Refrescos con temporizador (0,25 s / 1 s); `LateUpdate` solo reconstruye cuando `pendingScreenLayout` está marcado. Los `Resources.Load` del archivo viven en `LoadResources`/construcción puntual, no en el bucle. |
| `UI/PhoneUIController.Mapa.cs` / `SwitchOutfit` | `FindAnyObjectByType<PlayerController>` | Solo al reconstruir el mapa o cambiar de atuendo (evento), no por frame. |
| `UI/PrologueVisualController.cs` | `LateUpdate` | Solo re-layout si cambian ancho/alto de pantalla. |
| `UI/LevelUpModalUI.cs` | `LateUpdate` | `PositionPanel` es aritmética sobre rects con setters idempotentes; la descripción pendiente se aplica una vez. |
| `UI/FloatingText.cs` / `FoodUIBounce.cs` / `JuicyButton.cs` / `FrenzyUI.cs` | `Update` | Animaciones puras (color/escala/posición); sin búsquedas ni cargas. |
| `UI/MainMenuJuiceController.cs` | `Update`/corrutinas | Partículas sobre listas cacheadas; sin `new List` ni LINQ por frame. |
| `UI/MainMenu/AmbientCharacterSpawner.cs` | `LateUpdate` → `RefreshPresentation` | Usa `corners` reutilizado y listas ya instanciadas; el `Sort` solo ocurre cuando hay desorden. |
| `UI/MainMenu/MainMenuVisualController.cs` | `LateUpdate` | Asignaciones idempotentes de `Text`/`RectTransform` (Unity compara antes de aplicar) y aritmética de rects. |
| `Phone/CustomRadioManager.cs` / `Phone/UnifiedMusicHub.cs` / `Phone/MusicProviders/LocalMusicImportService.cs` | `Update` | Comprobaciones de estado y colas; `UnifiedMusicHub` está limitado a 1 chequeo cada 6 s. |
| `Managers/CustomerManager.cs` / `FrenzyManager.cs` / `PreservationManager.cs` / `WorldClockManager.cs` | `Update` | Temporizadores acumulativos o flags; sin búsquedas/cargas por frame. |
| `Managers/RestaurantOperatingManager.cs` | `LateUpdate` | `CompleteCloseIfEmpty` cortocircuita salvo en estado `Closing`; consulta el conteo de clientes (necesario por frame para cerrar al vaciarse). |
| `Managers/ContextualTutorialManager.cs` | `Update` → `CanShowContextualBanner` | Solo corre con banners pendientes; `TutorialUI.Instance` y `HelperIntroDialogUI.Instance` son auto-propiedades y `PhoneUIController.Instance` solo escanea si es null. Ver nota. |

## Documentado como pendiente (no corregido por riesgo/alcance)

1. **`PhoneUIController.Instance` y `RecipeManager.Instance` con búsqueda de escena cuando son null.**
   `WorldClockManager.InitializeMenuSpecials()` hace `while (RecipeManager.Instance == null ...) yield return null`; si `RecipeManager` no existe en una escena, el getter escanea la escena cada frame hasta que exista. Igual ocurre con `PhoneUIController.Instance` en `ContextualTutorialManager.CanShowContextualBanner` mientras haya un banner pendiente y el teléfono no exista. Hoy ambos existen en gameplay, por lo que no se cambió el getter (afectaría a todo el proyecto y sale del alcance de esta tarea). Recomendación: cachear el resultado negativo de estos singletons en una tarea dedicada.
2. **Refresco periódico de paneles de comandas (`OrderBoardUI` 0,25 s, `TableOrderNotesUI` 0,4 s).** Es diseño (timers de paciencia); convertirlo a dirty-flags sería una tarea funcional mayor.
3. **Navegación de foco por frame en modales abiertos (`HUDController.HandleGamepadModalInput`, `CookStationUI.LateUpdate`).** `EnsureModalSelection` solo enumera selectables cuando la selección actual no es válida; se mantiene por ser interacción de UI y no un bucle de reasignación.

## Archivos modificados

- `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs`
- `Assets/_Projet/Scripts/UI/TutorialUI.cs`
- `Assets/_Projet/Scripts/Managers/MiracleManager.cs`
- `Assets/_Projet/Scripts/Managers/SeasonManager.cs`

Sin cambios en: `SaveManager`, `AudioManager`, `PauseMenuUI`, `EscapeRouter`, `StoryCampaignUI`, `RecipeMasteryManager`, `PrologueController`, `MainMenuController`, `SaveData` ni fórmulas de precios/tiempos.

## Pendiente de verificación

Compilación y suites en Unity (batchmode) quedan a cargo del siguiente paso con Unity disponible: no se ejecutó el motor en esta tarea. Cambios compatibles con C# ya usado en el proyecto (tuplas y patrones existentes en los mismos archivos).
