# QA_TUTORIAL_UI — Auditoría de Interfaz del Tutorial (Móvil Apaisado y PC)

**Fecha:** 2026-12-22  
**Agente:** Antigravity (Gemini Hydrogen Medium)  
**Alcance:**
- `Assets/_Projet/Scripts/UI/TutorialUI.cs` (editado)
- `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs` (editado)
- `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs` (editado)
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (solo lectura)
- `Assets/_Projet/Scripts/Core/Editor/QaTutorialUiEditModeTests.cs` (nuevo, pruebas EditMode)

---

## 1. Matriz de Verificación

| Criterio | Estado | Evidencia / Corrección |
| :--- | :--- | :--- |
| Higiene de raycasts (pergamino, retrato, textos con `raycastTarget = false`; `NextBtn` y `SkipBtn` con `raycastTarget = true`) | PASS | `TutorialUI.cs:290,318,350,352,369,387,404,456,529` (`false`) y `428,496` (`true`). |
| Sin fondos con raycast activos al cerrar | CORREGIDO | `TutorialUI.cs:225-235` (`HideTutorialPanel`) y `:475,481` ahora desactivan `canvasGroup.blocksRaycasts`, `canvasGroup.interactable`, `canvasGroup.alpha = 0`, `tutorialRaycaster.enabled = false` y `panelRoot`. |
| Panel no tapa el objeto que el paso pide tocar (reubicación si hay solapamiento) | CORREGIDO | `TutorialUI.cs:95,620,623-710,842` (`RelocateIfOverlappingTarget`) consulta el objetivo activo en `TutorialTargetIndicator` y reubica el panel si solapa el botón UI o el objeto en pantalla. |
| Indicador apunta al objeto correcto y se oculta si no existe | CORREGIDO | `TutorialTargetIndicator.cs:116,270-286,357-389`: oculta si `currentTarget` es nulo/desactivado (`!activeInHierarchy`), si `statusArrow` pierde su padre activo, o si `hud.openCloseButton` está inactivo; resuelve `arrowRenderer != null` al crear la flecha UI. |
| Fuentes mínimo 14 pt y textos sin cortar en 2400x1080, 1280x720 y PC | CORREGIDO | Fuentes base: 20 pt (`speakerNameText`), 15 pt (`stepBadgeText`, `nextButtonText`, `skipButtonText`), 18 pt (`instructionText`). `TutorialUI.cs:595-607` calcula dinámicamente `speakerHeight`, `badgeHeight` y `top` con `preferredHeight` para evitar recortes con escala grande. |
| Botón Saltar pide confirmación o es claro | PASS | `TutorialUI.cs:41-43,538-565,720-738`: doble pulsación con etiqueta `"¿Seguro? ✕"` y ventana de 3 s. |
| Tutorial contextual no se superpone con principal, ayudante ni teléfono | CORREGIDO | `ContextualTutorialManager.cs:43-88,118-163`: `CanShowContextualBanner()` bloquea banners mientras esté activo `TutorialManager`/`TutorialUI`, `HelperIntroDialogUI.IsModalVisible` o `PhoneUIController.BlocksWorldInput`, y encola el tip pendiente sin marcar `PlayerPrefs` hasta que se despeje la pantalla. |

---

## 2. Hallazgos Detallados (`archivo:línea`) y Correcciones

1. **Solapamiento entre `TutorialUI` y el objeto/botón objetivo (`TutorialUI.cs:275-282, 566-619`)**
   - **Hallazgo:** `TutorialUI` fijaba el panel en `anchoredPosition = (0, -145)` sin verificar si cubría el botón del HUD (`openCloseButton`), el teléfono (`PhoneTab`/`Tile_Tienda`) o el objeto del mundo en pantallas apaisadas (2400x1080, 1280x720) o con texto grande.
   - **Corrección:** Se agregó `RelocateIfOverlappingTarget()` (`TutorialUI.cs:623-710`) invocado tras `LayoutPanel()`, `ShowStep()` y en `Update()`. Prueba alternativas (arriba estándar, abajo sobre dock móvil, arriba pegado al borde, abajo pegado al borde) hasta encontrar una sin solapamiento.

2. **Posible recorte de `speakerNameText` / `stepBadgeText` con escala tipográfica grande (`TutorialUI.cs:584-590`)**
   - **Hallazgo:** Las alturas de `speakerNameText` y `stepBadgeText` estaban fijas en `34f`/`50f`, pudiendo recortar texto si `UIFontHelper.LargeTextScale` incrementa `preferredHeight`.
   - **Corrección:** `TutorialUI.cs:595-607` calcula `speakerHeight` y `badgeHeight` con `Mathf.Ceil(preferredHeight) + 4f` y ajusta `top` acorde.

3. **Cierre sin limpiar `CanvasGroup` y `GraphicRaycaster` (`TutorialUI.cs:222-226, 461-471`)**
   - **Hallazgo:** `HideTutorialPanel()` y el callback de `NextBtn` desactivaban `panelRoot` pero no reseteaban `canvasGroup.blocksRaycasts`/`interactable`/`alpha` ni `tutorialRaycaster.enabled`.
   - **Corrección:** `TutorialUI.cs:225-235` deshabilita explícitamente `canvasGroup` y `tutorialRaycaster`, y `ShowTutorialPanel()` (`:209-222`) los rehabilita; `NextBtn` reutiliza `HideTutorialPanel()`.

4. **Indicador con objetivo desactivado o padre UI inactivo (`TutorialTargetIndicator.cs:100-108, 241-258`)**
   - **Hallazgo:** `Update()` no ocultaba el indicador si `currentTarget` seguía existiendo pero pasaba a `!activeInHierarchy`, ni si `statusArrow.parent` se desactivaba. `RefreshServiceTarget()` tampoco verificaba `hud.openCloseButton.gameObject.activeInHierarchy` ni `arrowRenderer != null`.
   - **Corrección:** Guardas en `TutorialTargetIndicator.cs:116,124,270-286` y métodos de consulta `HasActiveTarget`, `TryGetActiveWorldTargetPosition`, `TryGetActiveUITarget` (`:357-389`).

5. **Superposición de `ContextualTutorialManager` con tutorial principal, ayudante y teléfono (`ContextualTutorialManager.cs:66-138`)**
   - **Hallazgo:** `TriggerExperimentTutorial`, `TriggerDiscoveryTutorial`, `TriggerMasteryTutorial`, `TriggerLevelTutorial` y `TriggerChefMatiasTutorial` mostraban `FloatingTextManager` y marcaban `PlayerPrefs` inmediatamente, incluso durante el tutorial principal (`CookFirstDish`/`ServeCustomer`), el diálogo de ayudante (`HelperIntroDialogUI`) o con el teléfono abierto (`PhoneUIController`).
   - **Corrección:** `ContextualTutorialManager.cs:43-88` añade `CanShowContextualBanner()` y `TryShowOrQueueBanner()` para diferir el banner y el guardado en `PlayerPrefs` hasta que no haya tutorial principal ni modales activos.

---

## 3. Verificación

- **Pruebas EditMode creadas:** `Assets/_Projet/Scripts/Core/Editor/QaTutorialUiEditModeTests.cs` (`[Category("VDC_QA_TUTORIAL_UI")]`, 5 casos).
- **Unity EditMode/PlayMode:** `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Balance de llaves estático:** `PASS` (`diff = 0` en los 4 archivos C#).
