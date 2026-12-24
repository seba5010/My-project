# QA_BOTON_ATRAS — Auditoría del Botón Atrás de Android (KeyCode.Escape / Input System)

**Fecha**: 2026-12-24  
**Ámbito**: `EscapeRouter`, `EscapePriority`, `PauseMenuUI`, `PhoneUIController`, `CookStationUI`, `OrderBoardUI`, `InventoryUI`, `StaffMenuUI`, `DaySummaryUI`, `BuildManager` / `BuildUI`, `TutorialUI`, `HelperIntroDialogUI`, `03_Prologue` (`PrologueController`), `01_MainMenu` (`MainMenuController`), y paneles auxiliares registrados en `EscapeRouter` (`QuestUI`, `StoryCampaignUI`).

---

## 1. Resumen de Verificación por Criterio

| Criterio | Estado | Resultado |
| :--- | :--- | :--- |
| **a) Un solo toque cierra solo el panel superior visible y no abre pausa en el mismo frame** | **Aprobado (con corrección)** | `EscapeRouter.TryConsume` y `ConsumeEscape()` garantizan un único consumo por frame y prioridad estricta (`Dialog 60 > Kitchen 50 > Phone 40 > Panel 30 > Pause 20 > World 10`). Se corrigió `PauseMenuUI` / `PhoneUIController` para que si `isPaused` es `true`, Atrás cierre la pausa antes que el teléfono. |
| **b) Todo cerrado en `02_Restaurant` abre pausa y desde pausa la cierra sin salir del juego** | **Aprobado** | `PauseMenuUI.ProcessEscapeAndBack` abre la pausa cuando no hay modales superiores y, desde la pausa, cierra submodales (`MobileTouchControlsUI.isEditMode`, `touchSettingsModalRoot`) o llama `TogglePause()`/`Resume()`, sin salir nunca del juego sin confirmación. |
| **c) En modo construcción Atrás cancela el objeto en mano antes de salir del modo** | **Corregido** | Se detectó que `BuildUI.Update()` llamaba directamente a `OnCloseClicked()` (`SetBuildMode(false)`), saliendo del modo construcción sin cancelar antes el objeto en mano (`selectedFurniture` / `IsMovingExistingObject`), y que `BuildManager` no procesaba Escape si `BuildUI` estaba inactivo ni bloqueaba `PauseMenuUI`. Corregido en `BuildUI.cs`, `BuildManager.cs` y `EscapeRouter.cs`. |
| **d) En `03_Prologue` y `01_MainMenu` Atrás hace algo coherente y no deja pantalla negra** | **Corregido** | `PrologueController.HandleBackPressed()` retrocede paso a paso (`5/4 -> 2`, `3 -> 2`, `2 -> 1`, `1 -> 0`) y en el paso 0 vuelve a `01_MainMenu` solo si `SceneAvailability.CanLoad("01_MainMenu")`. En `MainMenuController.HandleBackPressed()`, se agregó el cierre de `sceneErrorModal` antes de llegar a la raíz del menú en móvil. |
| **e) Ningún panel queda registrado en `EscapeRouter` tras destruirse o desactivarse** | **Corregido** | `OrderBoardUI`, `QuestUI` y `StoryCampaignUI` carecían de `OnDisable()` con `EscapeRouter.Unregister(this)`; `CookStationUI` no llamaba `Unregister` en `OnDestroy()`; `PhoneUIController.OnDisable()` solo desregistraba si `opened` era `true`. Todos quedaron cubiertos. |

---

## 2. Bugs Confirmados y Correcciones Mínimas Aplicadas

1. **`BuildUI.cs` (`Update`)**:
   - **Bug**: Al pulsar Atrás/Escape con `selectedFurniture != null` o `IsMovingExistingObject == true`, llamaba a `OnCloseClicked()` (`SetBuildMode(false)`) en lugar de cancelar primero el objeto en mano. Además, `IsEscapePressed()` llamaba a `Input.GetKeyDown(KeyCode.Escape)` sin `try/catch (InvalidOperationException)`.
   - **Fix**: Usa `EscapeRouter.TryConsume(EscapePriority.Panel)` y, si hay objeto seleccionado o en movimiento, invoca `BuildManager.Instance.CancelSelection()` sin salir del modo construcción; en el siguiente toque sale del modo. `IsEscapePressed()` delega en `EscapeRouter.IsEscapePressedThisFrame()`.

2. **`BuildManager.cs` (`Update` / `ProcessEscapeInBuildMode`) y `EscapeRouter.cs` (`HasHigherPriorityModalOpen`)**:
   - **Bug**: Si `BuildManager.isBuildMode` estaba activo con `BuildUI` inactivo, `EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause)` no detectaba `UIInputFocusGuard.IsBuildModeActive`, permitiendo abrir la pausa en lugar de cancelar/salir del modo construcción.
   - **Fix**: `EscapeRouter.HasHigherPriorityModalOpen` ahora considera `UIInputFocusGuard.IsBuildModeActive` para prioridades `< EscapePriority.Panel`, y `BuildManager` agrega `Update()` -> `ProcessEscapeInBuildMode()` para cancelar selección antes de salir del modo.

3. **`InventoryUI.cs` (`IsEscapePressed`)**:
   - **Bug**: `Input.GetKeyDown(KeyCode.Escape)` sin guarda `InvalidOperationException` cuando solo está activo el nuevo Input System.
   - **Fix**: Delega en `EscapeRouter.IsEscapePressedThisFrame()`.

4. **`PauseMenuUI.cs` (`Update`) y `PhoneUIController.cs` (`Update`, `OnDisable`)**:
   - **Bug**: Si la pausa estaba abierta mientras el teléfono figuraba abierto, `if (phoneOpen) return;` en `PauseMenuUI.Update()` impedía cerrar la pausa con Escape. Además, `PhoneUIController.OnDisable()` solo desregistraba si `opened` era `true`.
   - **Fix**: `if (phoneOpen && !isPaused) return;` en `PauseMenuUI.cs`; `!PauseMenuUI.IsPaused` en `PhoneUIController.Update()`; `EscapeRouter.Unregister(this)` incondicional en `PhoneUIController.OnDisable()`.

5. **`OrderBoardUI.cs`, `QuestUI.cs`, `StoryCampaignUI.cs`, `CookStationUI.cs`**:
   - **Bug**: Faltaba `EscapeRouter.Unregister(this)` en `OnDisable()` (`OrderBoardUI`, `QuestUI`, `StoryCampaignUI`), en `HandleSceneLoaded` (`OrderBoardUI`) y en `OnDestroy()` (`CookStationUI`).
   - **Fix**: Agregado `EscapeRouter.Unregister(this)` en dichos puntos.

6. **`MainMenuController.cs` (`HandleBackPressed`)**:
   - **Bug**: Si `sceneErrorModal` estaba abierto en móvil, Atrás caía al caso raíz (`OnQuitClicked()`) sin cerrar el modal.
   - **Fix**: Cierra `sceneErrorModal` y restaura el foco al botón principal antes de evaluar los demás paneles o la salida móvil.

---

## 3. Pruebas Agregadas

- **`Assets/_Projet/Scripts/Core/Editor/BotonAtrasEditModeTests.cs`**:
  - `UnSoloToque_CierraSoloPanelSuperior_YNoAbrePausaEnMismoFrame`
  - `TodoCerrado_AtrasAbrePausa_YDesdePausaLaCierra`
  - `ModoConstruccion_ConObjetoEnMano_AtrasCancelaAntesDeSalir`
  - `PrologueYMainMenu_AtrasRetrocedePaso_OCierraModal`
  - `PanelesDesactivadosODestruidos_NoQuedanRegistradosEnEscapeRouter`
  - Usa `MockSaveManager` en memoria, sin `DontDestroyOnLoad`, sin `while` sin límite, y acceso por reflexión para miembros `private`/`internal`.

---

## 4. Verificación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (154 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```
