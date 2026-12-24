# FIX_PASS130_AGY

## Resumen de correcciones

### 1) `TutorialUiEditModeTests` (x14 fallas en `pass130`: `Set Method not found for 'Instance'`)
- **Causa raíz**: `PhoneUIController.Instance` es una propiedad de solo lectura (`get` sin `set`) respaldada por el campo estático privado `active`, y `TutorialUI.Instance`, `TutorialTargetIndicator.Instance` y `OrderBoardUI.Instance` usan propiedades con `private set` respaldadas por `<Instance>k__BackingField`. El helper `SetStatic` en `Assets/_Projet/Scripts/Core/Editor/TutorialUiEditModeTests.cs` intentaba usar `PropertyInfo.SetValue` sobre `"Instance"`, lanzando `ArgumentException: Set Method not found for 'Instance'` en `SyncPhoneRaycastBlock_DisablesTutorialRaycastsWhilePhoneOpen` y en `TearDown`.
- **Corrección**:
  - En `Assets/_Projet/Scripts/Core/Editor/TutorialUiEditModeTests.cs`:
    - Se reemplazó `SetStatic` para resolver únicamente campos estáticos reales (`GetField` con `BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic` y respaldo `<{fieldName}>k__BackingField`), sin invocar `PropertyInfo.SetValue`, fallando explícitamente con `Assert.Fail` / `Assert.IsNotNull` si el campo no existe.
    - Se actualizaron las llamadas en `TearDown`, `CreateTutorialUI`, `CreateIndicator` y `SyncPhoneRaycastBlock_DisablesTutorialRaycastsWhilePhoneOpen` para usar los campos reales:
      - `SaveManager`: `_instance`
      - `TutorialManager`: `_instance`
      - `TutorialUI`: `<Instance>k__BackingField`
      - `TutorialTargetIndicator`: `<Instance>k__BackingField`
      - `PhoneUIController`: `active`
      - `OrderBoardUI`: `<Instance>k__BackingField`

### 2) `BotonAtrasEditModeTests` y `MainMenuController`
- **a) `ModoConstruccion_ConObjetoEnMano_AtrasCancelaAntesDeSalir` (línea 144)**:
  - **Causa raíz**: `BuildManager.Instance` es una propiedad auto-implementada con campo de respaldo `<Instance>k__BackingField`, no `_instance`. En `BotonAtrasEditModeTests.cs`, `GetStaticField` / `SetStaticField` buscaban `"_instance"` y silenciosamente no hacían nada (`if (fi != null)`), por lo que `BuildManager.Instance` no apuntaba a la instancia creada en la prueba y `EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause)` devolvía `false`.
  - **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/BotonAtrasEditModeTests.cs`, se actualizó `SetUp`, `TearDown` y `ModoConstruccion_ConObjetoEnMano_AtrasCancelaAntesDeSalir` para usar `"<Instance>k__BackingField"` en `BuildManager`, y se añadió `Assert.IsNotNull` en `GetStaticField` y `SetStaticField` para evitar fallos silenciosos.
- **b) `PanelesDesactivadosODestruidos_NoQuedanRegistradosEnEscapeRouter` (línea 210)**:
  - **Causa raíz**: `OrderBoardUI.OnDisable`, `QuestUI.OnDisable` y `StoryCampaignUI.OnDestroy` sí llaman a `EscapeRouter.Unregister(this)`, pero en Unity EditMode `SetActive(false)` y `DestroyImmediate` no invocan automáticamente `OnDisable`/`OnDestroy` en `MonoBehaviour`s sin `[ExecuteAlways]`.
  - **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/BotonAtrasEditModeTests.cs`, se agregó el helper `InvokePrivate` y se invocan `OnDisable` (para `OrderBoardUI` y `QuestUI` tras `SetActive(false)`) y `OnDestroy` (para `StoryCampaignUI` antes de `DestroyImmediate`).
- **c) `PrologueYMainMenu_AtrasRetrocedePaso_OCierraModal` (`MainMenuController.HandleBackPressed` línea 572)**:
  - **Causa raíz**: `MainMenuController.HandleBackPressed` (y el listener del botón `VOLVER` del modal de error) llamaban a `Destroy(...)` directamente, lo que emite un `[Error]` en EditMode.
  - **Corrección**: En `Assets/_Projet/Scripts/UI/MainMenuController.cs`, se reemplazó `Destroy(modal)` / `Destroy(modalGO)` por `if (Application.isPlaying) Destroy(...); else DestroyImmediate(...);`.

### 3) `TutorialToStoryEditModeTests.Shortcuts_RespectTextFocusAndKeepSkipConfirmation` (línea 293)
- **Causa raíz**: En `pass130`, `CocinaUiEditModeTests` se ejecutó antes que `TutorialToStoryEditModeTests` e invocó `CookStationUI.Close()`, lo cual llama a `UIInputFocusGuard.KitchenClosed()`, fijando `UIInputFocusGuard.kitchenClosedFrame = Time.frameCount`. Como en EditMode `Time.frameCount` no avanza entre pruebas y `EscapeRouter.ResetForTests()` no reiniciaba los contadores estáticos de `UIInputFocusGuard`, `UIInputFocusGuard.KitchenBlocksInput` quedó en `true` durante `TutorialToStoryEditModeTests`, haciendo que `TutorialUI.ShortcutsAllowed()` devolviera `false` e ignorara `Press(next: true)`.
- **Corrección**:
  - En `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`: se agregó `internal static void ResetForTests()` que reinicia `escapeHandledFrame = -1` y `kitchenClosedFrame = -1` (sin alterar el comportamiento en PlayMode).
  - En `Assets/_Projet/Scripts/UI/EscapeRouter.cs`: `EscapeRouter.ResetForTests()` ahora invoca `UIInputFocusGuard.ResetForTests()`.
  - En `Assets/_Projet/Scripts/Core/Editor/TutorialToStoryEditModeTests.cs`: `CleanupSceneObjects()` invoca `EscapeRouter.ResetForTests()` para asegurar aislamiento de estado entre pruebas.

## Verificación (`precompila.py`)
Resultado de `python Reports/Dispatch/precompila.py` (código de salida 0):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (154 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
