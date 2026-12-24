# Informe RENDIMIENTO_UPDATE — Revisión de búsquedas en Update / LateUpdate

## Resumen
Se auditaron los 14 scripts indicados en `Assets/_Projet/Scripts` buscando llamadas a `FindObjectsByType`, `FindFirstObjectByType`, `FindObjectOfType`, `GameObject.Find` o `GetComponentsInChildren` ejecutadas dentro de `Update()` o `LateUpdate()` (directamente o mediante métodos auxiliares invocados desde ellos) sin caché o intervalo.

11 de los 14 scripts ya contaban con caché, banderas `dirty` o intervalos (`0.25s`–`0.5s`) en sus rutas de `Update`/`LateUpdate`. En los 3 scripts donde existían búsquedas repetibles sin caché en rutas invocadas desde `Update()`, se aplicó caché con validación de instancia destruida/cambiada.

## Cambios realizados (`archivo:línea`)

1. **`Assets/_Projet/Scripts/Customers/CustomerController.cs:1001-1047`**
   - En `ResolveCharacterRenderer()` (invocado desde `Update()` -> `UpdateOrderBubbleBobbingOrLayout()`), se reemplazó la llamada que asignaba un array `GetComponentsInChildren<SpriteRenderer>(true)` cada frame cuando `characterRenderer == null` por una búsqueda cacheada con lista reutilizable `_cachedCharacterRenderers` y bandera `_characterRendererLookupExhausted`, reiniciada únicamente en `OnTransformChildrenChanged()` o al asignarse `characterRenderer`.

2. **`Assets/_Projet/Scripts/Input/TouchInputManager.cs:48-49` y `122-145`**
   - En `IsTouchOverDraggedFurniture(Vector2 screenPos)` (invocado desde `Update()` -> `HandleNewInputSystem()`, `HandleTouches()` y `HandleMouseInput()`), se cacheó la instancia `build.ghostPreviewInstance` en `_cachedGhostPreview` junto con sus `SpriteRenderer` en `_cachedGhostRenderers` (`GetComponentsInChildren(false, _cachedGhostRenderers)`), evitando re-consultar hijos y asignar arrays mientras no cambie o se destruya el preview.

3. **`Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:62` y `209-214`**
   - En `EnsureAmbientOverlay()` (invocado desde `UpdateDayNightVisuals()`, llamado por `Update()` cuando cambia la franja horaria), se agregó la bandera `ambientOverlayLookupDone` para evitar llamadas repetidas a `GameObject.Find("DayNight_AmbientOverlay")` cuando el objeto heredado no existe en la escena.

## Estado de los otros 11 scripts auditados (ya cacheados/throttled)
- `Assets/_Projet/Scripts/Building/KitchenPartitionGridSync.cs:53-68`: `Update()` solo llama a `RefreshWallCache()` cuando `dirty == true` y limpia `dirty = false` inmediatamente.
- `Assets/_Projet/Scripts/Crafting/CraftingStation.cs:104-125`: `Update()` solo ejecuta `TickWithoutManager()` sin búsquedas en escena/jerarquía.
- `Assets/_Projet/Scripts/Input/CameraController2D.cs:175-225`: `Update()` reintenta `FindAndFollowPlayer` solo si `targetToFollow == null` y tras el intervalo `_nextPlayerSearchTime`.
- `Assets/_Projet/Scripts/UI/CookStationUI.cs:438-506`: `LateUpdate()` solo llama `GetComponentInParent<ScrollRect>()` cuando cambia `current != lastFocus`.
- `Assets/_Projet/Scripts/UI/FrenzyUI.cs:287-315`: `Update()` solo invoca `EnsureUIHierarchy()` si `bannerRoot == null || centerAlertRoot == null`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:524-580` y `797-830`: `LateUpdate()` solo ejecuta `GetComponentsInChildren<LayoutElement>()` cuando `pendingScreenLayout == true`, desactivando la bandera en el mismo frame.
- `Assets/_Projet/Scripts/UI/PrologueController.cs:206-255`: `Update()` solo procesa entrada de teclado/gamepad sin búsquedas.
- `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:172-215`: `LateUpdate()` solo invoca `EnsureCanvasIntegrity()` cuando `layoutCanvas == null` o cambia la jerarquía/parentesco.
- `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs:98-107`: `Update()` limita `RefreshNotes()` cada `0.4s` y usa `OrderedTableCache` basado en `Table.ActiveTables` en runtime.
- `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:346-350`: `Update()` limita `RefreshServiceTarget()` y `RefreshPhoneTarget()` con `nextServiceCheck` (`+0.25f`) y `FindPhoneShopTile` cachea `shopTileCache`.
- `Assets/_Projet/Scripts/Workers/WorkerController.cs:343-376`: `LateUpdate()` protege `GetComponentInChildren<SpriteRenderer>()` con `characterRenderer == null && !characterRendererLookupExhausted`.

## Prueba EditMode agregada
- **`Assets/_Projet/Scripts/Core/Editor/RendimientoUpdateEditModeTests.cs`**
  - `UpdateAndLateUpdate_DoNotPerformUncachedLookups`: lee el texto de los 14 scripts y falla si encuentra `FindObjectsByType`, `FindFirstObjectByType`, `FindObjectOfType`, `GameObject.Find` o `GetComponentsInChildren` dentro de `Update()` o `LateUpdate()` sin guarda de caché o intervalo.
  - `UpdateHelpers_RetainCacheGuards`: verifica la presencia de las guardas en `CustomerController`, `TouchInputManager` y `DayNightVisualController`.

## Verificación (`python Reports/Dispatch/precompila.py`)
- `Assembly-CSharp`: **0 errores** (6 archivos nuevos)
- `Assembly-CSharp-Editor`: **0 errores** (99 archivos nuevos)
- `Jugador-PC`: **0 errores** (6 archivos nuevos)
- `Jugador-Android`: **0 errores** (6 archivos nuevos)
