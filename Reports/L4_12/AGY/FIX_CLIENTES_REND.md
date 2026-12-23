# FIX_CLIENTES_REND — Invitación de ayudante y rendimiento de clientes/arranque

**Fecha:** 2026-12-22
**Ámbito:** Tarea 1 (bug de invitación de ayudante en `PENDIENTES_LANZAMIENTO.md` §B) y Tarea 2 (verificación y corrección de hallazgos 2, 5, 9 y 12 de `Reports/L4_12/AGY/AUDIT_RENDIMIENTO_MOVIL.md`).
**Estado de pruebas:** EditMode `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).

---

## 1. Tarea 1 — Invitación repetida y sustitución de ayudante contratado

### Causa raíz
- `CustomerManager.HandleCustomerServed` (`CustomerManager.cs:340-343`) solo comprobaba `customersServedTotal >= helperIntroCustomersRequired && !helperIntroTriggered`, sin verificar si `selectedHelperCharacterID` ya tenía un ayudante contratado.
- `HelperIntroDialogUI.ShowIfAvailable()`, `OpenInviteModal()`, `AcceptStrangerOffer()`, `OnConfirmHelperClicked()` y `TryHireHelper()` (`HelperIntroDialogUI.cs`) tampoco bloqueaban la oferta inicial cuando ya existía un ayudante contratado en `SaveData`, permitiendo volver a mostrar el diálogo y sobrescribir `selectedHelperCharacterID`.

### Corrección aplicada
- **`Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`**:
  - Añadido `internal static bool HasHiredHelper(SaveData data)` que valida que `selectedHelperCharacterID` no esté vacío, no coincida con el protagonista y (si resuelve en `CharacterSO.ResolveByID`) tenga `selectableAsHelper == true`.
  - Añadido `TryMarkHelperIntroSeenIfAlreadyHired()` que, si ya hay ayudante contratado, marca `helperIntroTriggered = true` y `helperSelectionSkipped = false` (guardando si cambió) y devuelve `true`.
  - Protegidos `ShowIfAvailable()`, `OpenInviteModal(CharacterSO)`, `AcceptStrangerOffer()` y `OnConfirmHelperClicked()` para cerrar/abortar sin abrir el modal ni contratar si ya existe ayudante.
  - Sobrecarga `TryHireHelper(CharacterSO, CharacterOutfit, bool allowReplace)` manteniendo `TryHireHelper(CharacterSO, CharacterOutfit)` con `allowReplace = true` para no romper el relevo intencional desde `StaffMenuUI.cs:404`. Las rutas de invitación inicial pasan `allowReplace: false`.
- **`Assets/_Projet/Scripts/Managers/CustomerManager.cs`**:
  - En `HandleCustomerServed`, si `HelperIntroDialogUI.HasHiredHelper(saveData)` es verdadero, marca `helperIntroTriggered = true` y `helperSelectionSkipped = false` (si no estaba marcado), guarda y retorna sin llamar a `ShowIfAvailable()`.

---

## 2. Tarea 2 — Verificación y corrección de hallazgos 2, 5, 9 y 12

### Hallazgo 2 (`CustomerController.cs` `Update()`) — **REAL, CORREGIDO**
- **Verificado en código**: `Update()` ejecutaba cada frame `UpdateOrderBubbleLayout(bob)`, que realizaba múltiples `transform.Find(...)`, `GetComponent<SpriteRenderer>()`, `GetComponentsInChildren<SpriteRenderer>(true)` (asignando un arreglo nuevo por frame en `GetBubbleBottomOffset()`), además de recalcular `Color.Lerp` y llamar `patienceCountdownUI.Refresh()` (que formatea strings cada frame aunque el segundo entero no cambie).
- **Corrección en `Assets/_Projet/Scripts/Customers/CustomerController.cs`**:
  - Cacheadas las referencias hijas de la burbuja (`EnsureBubbleChildCache()`) y reutilizada la lista `_cachedBubbleRenderers` en `GetBubbleBottomOffset()`.
  - Añadido `UpdateOrderBubbleBobbingOrLayout(float bobOffset)`: solo recalcula escala/iconos/textos cuando cambian sprite, icono, escala, estado, pose sentada, diálogo o posición X/Y; en frames de solo balanceo vertical (`bob`), actualiza únicamente `orderBubble.transform.localPosition`.
  - Cacheados `_lastPatienceBarRatio`, `_lastPatienceColorRatio` y `_lastPatienceCountdownSecond` para actualizar escala, `Color.Lerp` y `patienceCountdownUI.Refresh()` únicamente cuando hay cambio visible (y `Refresh()` solo 1 vez por segundo).
  - Conservado intacto `feet.isTrigger = false` en `EnsureNavigationPhysics()` (exigido por `NPCIntegrationSuiteEditModeTests`).

### Hallazgo 5 (`CustomerManager.cs` `Update()`) — **PARCIALMENTE REAL, CORREGIDO**
- **Verificado en código**: `IsRestoringWaitingDiners` ya evitaba reentrancia mientras la corrutina estaba activa, pero `restoreRoutine` no se almacenaba ni se detenía en `OnDestroy`/`OnDisable`, y `Update()` seguía evaluando `BuildManager.Instance`, `SaveManager.ExistingInstance` y `RestaurantOperatingManager.Instance` cada frame incluso tras completar la restauración y abrir el local.
- **Corrección en `Assets/_Projet/Scripts/Managers/CustomerManager.cs`**:
  - Añadido campo `restoreRoutine` (`Coroutine`), limpiado en `finally` de `RestoreWaitingDiners()`, en `OnDisable()` (cuando el GameObject se desactiva) y detenido en `OnDestroy()`.
  - Añadido retorno temprano en `Update()` cuando `restoredDiners && !float.IsNegativeInfinity(openedAt)`.

### Hallazgo 9 (`CustomerController.cs` `LateUpdate()` / `sortingOrder`) — **MATIZ VERIFICADO, CORREGIDO**
- **Verificado en código**: `UpdateSeatedSortingOrder()` **no** se llamaba desde `LateUpdate()` (solo al sentarse en líneas 1487 y 2630). Sin embargo, `LateUpdate()` sí recalculaba y reasignaba `characterRenderer.sortingOrder` cada frame durante `Entering`, `WalkingToTable` y `Leaving` aunque `transform.position.y` y `currentState` no hubieran cambiado.
- **Corrección en `Assets/_Projet/Scripts/Customers/CustomerController.cs`**:
  - Cacheados `_lastSortingState`, `_lastSortingPosY` y `_cachedDepthSortingOrder` en `LateUpdate()`, actualizando `characterRenderer.sortingOrder` únicamente al cambiar de estado o desplazarse en Y (`> 0.005f`).
  - Reiniciada la caché en `UpdateSeatedSortingOrder()` manteniendo su firma pública intacta (usada por `CustomerOrderBubbleTests`).

### Hallazgo 12 (`RestaurantBootstrap.cs` `FindObjectsByType`) — **REAL, CORREGIDO**
- **Verificado en código**: `RepairCanonicalSceneLayoutAtRuntime()` y `RegisterExistingSceneObjects()` ejecutaban búsquedas duplicadas de `VendorBuilding`, `CropPlot`, `ExpansionSign` y `Transform`, y `EnsureCoreManagers()` llamaba `FindAnyObjectByType<T>()` incluso cuando los singletons ya tenían `.Instance` / `ExistingInstance` (incluyendo doble búsqueda de `SaveManager`).
- **Corrección en `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`**:
  - `RepairCanonicalSceneLayoutAtRuntime(...)` devuelve por `out` los arreglos `VendorBuilding[]`, `CropPlot[]`, `ExpansionSign[]` y `Transform[]` (con `FindObjectsSortMode.None`) para reutilizarlos en `RegisterExistingSceneObjects()` sin repetir escaneos de escena.
  - `EnsureCoreManagers()` comprueba primero `Instance` / `ExistingInstance` antes de recurrir a `FindAnyObjectByType<T>()`.

---

## 3. Pruebas añadidas

- `Assets/_Projet/Scripts/Core/Editor/AyudanteInvitacionEditModeTests.cs`:
  1. `HandleCustomerServed_WithHiredHelperAndUnsetIntroFlag_MarksIntroTriggeredAndDoesNotShowDialog`
  2. `ShowIfAvailable_WithHiredHelperAndUnsetIntroFlag_DoesNotOpenModalAndMarksIntroTriggered`
  3. `OpenInviteModal_And_AcceptStrangerOffer_WithHiredHelper_NeverReplacesHelper`
  4. `TryHireHelper_AllowReplaceFalseBlocksReplacement_WhileStaffReplacementRemainsEnabled`
  5. `CustomerController_CachesSortingOrderAndCountdown_AndKeepsFeetColliderPhysical`
