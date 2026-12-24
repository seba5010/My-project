# FIX_SAFEAREA_PAUSA

## Alcance
- Tarea: punto (c) de `Reports/L4_12/AGY/REV_PANTALLAS_ANDROID.md`.
- Restricciones respetadas: sin Unity, sin git commit/push/reset/checkout/clean/stash/add, sin borrar archivos, sin instalar paquetes, sin tocar arte/escenas/QuestSO original, sin tocar `SaveData` ni fórmulas de precios/tiempos.
- Solo se editaron scripts de UI/runtime (no Editor, no ciudad) y se creó el test EditMode solicitado + este informe.

## Hallazgos verificados en código

### 1) `PauseMenuUI.BuildUI` duplicaba `SafeAreaFitter`
- Archivo: `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- Antes: `BuildUI()` creaba `PauseSafeArea` y hacía `safe.AddComponent<SafeAreaFitter>();` sin revisar si ya existía.
- Además, `BuildUI()` no tenía guarda de doble ejecución, por lo que una segunda llamada reconstruía la UI y podía dejar duplicados.
- Verificación: inspección directa de `BuildUI()` (líneas alrededor de 273-280 antes del cambio). Hallazgo real.

### 2) `screenMatchMode` faltaba explícito en PauseMenuUI y HUDController
- `PauseMenuUI.BuildUI()` configuraba `uiScaleMode`, `referenceResolution` y `matchWidthOrHeight = 0.5f`, pero no `screenMatchMode`.
- `HUDController` (canvas de notificación fallback en `EnsureNotificationBanner`) también configuraba `matchWidthOrHeight = 0.5f` sin `screenMatchMode` explícito.
- Hallazgo real (cambio de comportamiento no esperado: solo se hace explícito el valor por defecto `MatchWidthOrHeight`).

### 3) Revisión del mismo patrón `AddComponent<SafeAreaFitter>()` (sin Editor ni ciudad)
Se revisaron los usos en `Assets/_Projet/Scripts` (excluyendo `Core/Editor`):

- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` — **sin guarda** (corregido).
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs` — tenía guarda en `AttachToSafeArea()` (`if (GetComponent<SafeAreaFitter>() == null)`) pero el camino de creación hacía `go.AddComponent<SafeAreaFitter>()` sin revisar; se agregó guarda defensiva mínima.
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs` — ya protegido (`GetComponent<SafeAreaFitter>() == null`).
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs` — creación de canvas hacía `AddComponent<SafeAreaFitter>()` sin revisar; se agregó guarda defensiva mínima.
- `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs` — ya protegido (condición antes de agregar).
- `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` — ya protegido.
- `Assets/_Projet/Scripts/UI/StoryDetailUI.cs` — ya protegido.
- `Assets/_Projet/Scripts/Narrative/V8/V8ConversationBubbleUI.cs` — ya protegido.
- `Assets/_Projet/Scripts/Core/Editor/CreateOrderBoardPrefabs.cs` y `RestaurantSceneSetupEditor.cs` — fuera de alcance (Editor) y no se tocaron.

No se tocaron `PrologueController` ni `HelperIntroDialogUI` (Antigravity).

## Cambios aplicados (mínimos)

### `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- Se agregó guarda de idempotencia al inicio de `BuildUI()`: `if (pauseButton != null) return;` para evitar reconstrucción completa si ya fue construido.
- Se hizo explícito `scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;` junto al `matchWidthOrHeight = 0.5f` existente.
- Se protegió la creación de `SafeAreaFitter` en `PauseSafeArea`: solo se agrega si no existe.

### `Assets/_Projet/Scripts/UI/HUDController.cs`
- Se hizo explícito `scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;` junto al `matchWidthOrHeight = 0.5f` existente en el canvas fallback de notificación.

### `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`
- Guarda defensiva mínima en el camino de creación: `if (safeParent == null && go.GetComponent<SafeAreaFitter>() == null) go.AddComponent<SafeAreaFitter>();`.

### `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs`
- Guarda defensiva mínima antes de agregar `SafeAreaFitter` al canvas creado por código.

## Test EditMode agregado
- `Assets/_Projet/Scripts/Core/Editor/SafeAreaSinDuplicadosEditModeTests.cs`
- Caso: `PauseMenuUI_BuildUI_Twice_LeavesSingleSafeAreaFitter`
- Estrategia: crea `PauseMenuUI` por `AddComponent` (EditMode, no llama `Start`), invoca `BuildUI()` dos veces por reflexión (método privado), y valida:
  - exactamente 1 `SafeAreaFitter` en hijos (`GetComponentsInChildren<SafeAreaFitter>(true)`),
  - existe `PauseCanvas/PauseSafeArea`,
  - ese `PauseSafeArea` tiene exactamente 1 `SafeAreaFitter`.
- Limpieza: destruye GO creado y resetea el singleton estático privado `PauseMenuUI.instance` por reflexión.

## Verificación
- `python Reports/Dispatch/precompila.py` **no ejecutado en esta sesión**: el entorno de ejecución disponible no expone shell/comando de proceso (solo herramientas de edición/búsqueda/lectura y `execute` JS restringido sin spawn). No se ejecutó Unity.
- Estado solicitado "0 errores en 4 configuraciones": **PENDIENTE DE CONFIRMAR** por Claude/usuario ejecutando `python Reports/Dispatch/precompila.py` en el entorno local.

## Riesgos / notas
- El cambio de `screenMatchMode` es explícito al valor por defecto de Unity (`MatchWidthOrHeight`), por lo que no debería alterar el layout; solo elimina ambigüedad.
- La guarda de idempotencia en `PauseMenuUI.BuildUI()` evita reconstrucción duplicada completa; es defensiva y no cambia el flujo normal (Start llama BuildUI una vez).
- No se modificaron firmas públicas.
- No se tocaron PrologueController, HelperIntroDialogUI, arte, escenas, QuestSO original, SaveData ni fórmulas de precios/tiempos.
