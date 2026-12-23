# FIX_SCENELOADED (L4_12 / AGY)

## Contexto
- Bug reportado (última pasada Unity): `MissingReferenceException: ShiftSummaryService destruido sigue recibiendo SceneManager.sceneLoaded` en `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:222` (`AttachOperatingManager` llamado desde `HandleSceneLoaded`).
- Restricciones respetadas: no se ejecutó Unity; no git commit/push/reset/checkout/clean/stash/add; no se borraron archivos; no se tocaron arte/escenas/QuestSO; no se cambió `SaveData` ni fórmulas de precios/tiempos; no se cambiaron firmas públicas; cambios mínimos.

## Causa raíz confirmada
- `ShiftSummaryService` se suscribía a `SceneManager.sceneLoaded` y `OrderBoardService.OnOrderFinalized` en `OnEnable()` (con `-=`/`+=`), pero:
  - `HandleSceneLoaded(Scene, LoadSceneMode)` no tenía guarda ante `this` destruido y llamaba directo a `AttachOperatingManager()`.
  - `OnDestroy()` solo limpiaba `Instance`; no desuscribía eventos estáticos ni soltaba el `RestaurantOperatingManager`.
- Si el objeto quedaba destruido sin pasar por la desuscripción efectiva del callback (caso de borde de lifecycle), la suscripción estática seguía viva y el callback accedía a miembros Unity (`isActiveAndEnabled` dentro de `AttachOperatingManager`) -> `MissingReferenceException`.

## Cambios aplicados
### `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs`
- Línea ~114-118: `HandleSceneLoaded` ahora sale temprano si `this == null` antes de llamar `AttachOperatingManager()`.
- Línea ~127-135: `OnDestroy()` ahora desuscribe eventos estáticos y limpia estado:
  - `OrderBoardService.OnOrderFinalized -= RecordOutcome;`
  - `SceneManager.sceneLoaded -= HandleSceneLoaded;`
  - `DetachOperatingManager();`
  - `CancelPendingClose(finalize: false);`
  - mantiene `if (Instance == this) Instance = null;`
- `OnDisable()` se mantiene con la misma limpieza (idempotente con OnDestroy).

## Auditoría grep (Assets/_Projet/Scripts, excluyendo `Narrative/Chapters/`)
Búsqueda: `SceneManager.sceneLoaded|SceneManager.sceneUnloaded|SceneManager.activeSceneChanged`.

Hallazgos (suscripciones) y estado:
- `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs:104-105` (`+=/-=` en OnEnable) y `:122` (`-=` en OnDisable) — **corregido** (guard en handler + cleanup en OnDestroy).
- `Assets/_Projet/Scripts/UI/OrderBoardService.cs:64` (`+=` en `Initialize()` llamado desde `OnEnable`, protegido por flag `subscribed`) y `:88` (`-=` en `Shutdown()` llamado desde `OnDisable/OnDestroy`) — OK, sin doble suscripción por flag; no requiere cambio.
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:113-114` (`-=/+=` en `Start`) y `:147` (`-=` en `OnDestroy`) — OK.
- `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs:193-194` (`-=/+=` en `SubscribeToEvents()` desde `Start`) y `:224` (`-=` en `UnsubscribeFromEvents()` desde `OnDestroy`) — OK.
- `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs:76-77` (`-=/+=` en `SubscribeToEvents()` desde `Start`) y `:114` (`-=` en `UnsubscribeFromEvents()` desde `OnDestroy`) — OK.
- `Assets/_Projet/Scripts/Restaurant/Table.cs:564-565` (`SceneManager.sceneUnloaded -=/+=` en método estático `ResetActiveTableRegistry`, handler estático) — OK, no es instancia destruible.
- `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs:59-60` (estático, handler estático, patrón `-=/+=`) — OK.
- `Assets/_Projet/Scripts/Building/KitchenRunContinuity.cs:38-39` (estático, handler estático, patrón `-=/+=`) — OK.
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:160` (suscripción estática en ctor estático, handler estático) — OK (sin riesgo de instancia destruida).
- `Assets/_Projet/Scripts/NPC/ChefMatiasWorldBootstrap.cs:21-22` (estático, handler estático, patrón `-=/+=`) — OK.
- `Assets/_Projet/Scripts/Urban/CityPropColliderBootstrap.cs:39-40` (estático, handler estático, patrón `-=/+=`) — OK.
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:21-22` (estático, handler estático, patrón `-=/+=`) — OK.
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:71-72` (estático, handler estático, patrón `-=/+=`) — OK.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:187-188` (suscripción estática a handler estático, patrón `-=/+=`) — OK.

No se encontraron suscripciones a `SceneManager.activeSceneChanged` en `Assets/_Projet/Scripts`.
No se encontraron suscripciones duplicadas Awake+OnEnable para sceneLoaded/sceneUnloaded/activeSceneChanged en scripts no-Chapters. Los casos MonoBehaviour revisados usan `OnEnable` con guard/`-=/+=` o `Start` con `-=/+=`.

## Prueba EditMode añadida
- `Assets/_Projet/Scripts/Core/Editor/FixSceneLoadedEditModeTests.cs` (`[Category("VDC_L4_12_FIX_SCENELOADED")]`)
  - `ShiftSummaryService_Destroy_ClearsSingletonInstance`: crea servicio, verifica `Instance` público, destruye y valida limpieza de singleton.
  - `ShiftSummaryService_DestroyedInstance_DoesNotThrowOnSceneLoaded`: destruye el servicio y dispara una carga de escena (`EditorSceneManager.NewScene`) para cubrir el camino real de `SceneManager.sceneLoaded`; no debe lanzar.

La prueba usa solo miembros públicos (`ShiftSummaryService.Instance` / componente público) y APIs públicas de Unity/Editor.

## Verificación local realizada
- Revisión por grep de `sceneLoaded/sceneUnloaded/activeSceneChanged` en `Assets/_Projet/Scripts` (excluyendo `Narrative/Chapters/`) antes y después del fix.
- No se ejecutaron tests Unity en este entorno (Unity lo corre el usuario/Claude según instrucción).

## Pendientes (no modificados por alcance)
- Ninguno requerido para este bug. Los bootstraps/handlers estáticos con suscripción global no presentan riesgo de instancia destruida; no se tocaron para evitar cambios innecesarios.
