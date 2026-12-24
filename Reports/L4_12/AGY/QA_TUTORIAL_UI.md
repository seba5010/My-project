# Informe QA_TUTORIAL_UI — Auditoría de Interfaz del Tutorial

**Fecha**: 2026-12-24
**Alcance**: Auditoría en código de `TutorialUI` y su relación con `TutorialManager`, `HUDController` (`RestaurantHUDPresentation`), `PhoneUIController`, `CookStationUI`, `OrderBoardUI`, `TutorialTargetIndicator` y `RestaurantExitDoorTrigger` frente a las reglas **R20** y **§4.6.1** de `AGENTS.md`.

---

## 1. Resumen Ejecutivo

- **Higiene de Raycasts (R20 y §4.6.1)**: Conforme. `panelBackground`, `innerParchment`, `avatarImage`, `avatarFrame`, `speakerNameText`, `stepBadgeText`, `instructionText` y las etiquetas de `NextBtn`/`SkipBtn` tienen `raycastTarget = false`. Solo `NextBtn` y `SkipBtn` mantienen `raycastTarget = true` y permanecen al frente (`SetAsLastSibling()`). Al ocultarse (`HideTutorialPanel`), se desactivan `panelRoot`, `tutorialRaycaster`, `canvasGroup.blocksRaycasts` y `canvasGroup.interactable`.
- **Relación con otros Canvas/Overlays**:
  - `PhoneUIController` (`sortingOrder = 850` > `TutorialSortingOrder = 300`): mientras el teléfono está abierto (`BlocksWorldInput`), `TutorialUI.SyncPhoneRaycastBlock()` deshabilita `tutorialRaycaster` y el `CanvasGroup` del banner.
  - `CookStationUI` (`sortingOrder = 10000` > `300`): inicia desactivado (`view.SetActive(false)`), cierra con toque exterior/`✕` (`SetAsLastSibling()`) y bloquea atajos del tutorial mientras está abierto (`UIInputFocusGuard.KitchenBlocksInput`).
  - `OrderBoardUI` (`sortingOrder = 200` < `300`): inicia cerrado (`ApplyClosedVisualState()` desactiva `panelRoot`, `backdropRoot`, `workersPanelRoot` y `GraphicRaycaster`).
- **Corrección mínima aplicada**:
  - Se detectó un bug en `TutorialUI.cs` (`EnsureVisualHierarchy` y `RelocateIfOverlappingTarget`) cuando `tutorialCanvas.scaleFactor < 1f` (p. ej. móvil vertical `720x1280` sobre scaler `1920x1080`, `scaleFactor ≈ 0.666`): los desplazamientos fijos `-145f` (arriba) y `96f` (abajo) no escalaban con `1 / scaleFactor`, pudiendo invadir `TopBar` (`140 / scale`) o `actionDock` (`68 / scale`). Se añadieron `TopClearOffset()` y `BottomClearOffset()` sin asignaciones por frame.

---

## 2. Verificación por Punto

### a) No bloqueo de objetivos en cada paso (móvil vertical y horizontal)
- `TutorialUI` usa `panelBackground.raycastTarget = false` e `innerParchment.raycastTarget = false`, evitando bloquear toques en el mundo fuera de `NextBtn` y `SkipBtn`.
- `TutorialUI.RelocateIfOverlappingTarget()` consulta `TutorialTargetIndicator.Instance` (tanto objetivos UI como `PhoneTab`, `Tile_Tienda`, `openCloseButton`, como objetivos de mundo proyectados a pantalla: `CropPlot`, `CookingStation`, `Table`) y reubica el banner entre `(1f, TopClearOffset())` y `(0f, BottomClearOffset())`.
- En móvil vertical (`1080x2400`, `720x1280`) y horizontal (`2400x1080`, `1280x720`), el banner se adapta con `PanelWidth()` y modo `compact` cuando `layoutWidth < 800f`.

### b) `NextBtn`, `SkipBtn`, `ServeCustomer` y bloqueo de salida a la ciudad
- `NextBtn` invoca `TutorialManager.NextStepFromButton()`:
  - Avanza los pasos informativos/guiados (`HarvestFirstCrop`, `CookFirstDish`, `ExplainMarketAndFarming`, `ExplainQuestsAndFinish`).
  - **No** salta `TutorialStep.ServeCustomer` (refresca el mensaje guía; solo el cobro satisfactorio acredita el servicio).
- `SkipBtn` implementa confirmación en 2 pulsaciones (`SkipConfirmationSeconds = 3f`) e invoca `TutorialManager.SkipTutorial()` -> `CompleteTutorial()`:
  - Marca `isTutorialActive = false`, `currentStep = TutorialStep.Completed`, guarda `SaveData.tutorialCompleted = true` / `tutorialStep = 5` y `PlayerPrefs`, y oculta el panel (`OnTutorialFinished` -> `HideTutorialPanel()`). No deja el tutorial a medias.
- `RestaurantExitDoorTrigger.IsExitAllowedByTutorial()` bloquea la salida a Vicuña mientras el tutorial esté activo/incompleto y la desbloquea al completarse o saltarse (sujeto a `CityAccessConfig`).

### c) Sin superposición con reloj, botón PAUSA ni dock de 3 botones
- `RestaurantHUDPresentation` ubica `TopBar` (y `DayNightClockUI`) en los primeros `140px` (apilado/móvil) u `82px` (escritorio) superiores, y `PauseMenuUI` ubica `PauseButton` en `(-16, -16)` tamaño `104x44` (`sortingOrder = 5000`).
- `actionDock` (3 botones en móvil/apilado) ocupa los `68px` inferiores (`56px + 12px` margen), respetando la reserva de `PhoneTab` (`215x62` en `(-24, 22)`).
- `TutorialUI` en `(1f, TopClearOffset())` queda por debajo de `TopBar`, reloj y `PAUSA`, y en `(0f, BottomClearOffset())` queda por encima de `actionDock` y `PhoneTab`.

### d) Tipografía >= 14 pt sin truncamiento
- `speakerNameText` = 20 pt, `stepBadgeText` = 15 pt, `instructionText` = 18 pt, `nextButtonText` = 15 pt, `skipButtonText` = 15 pt.
- `LayoutPanel()` calcula dinámicamente la altura vertical del banner a partir de `preferredHeight` de cada bloque de texto, evitando truncamiento en móvil vertical (`1080x2400`, `720x1280`), móvil horizontal (`2400x1080`, `1280x720`) y PC (`1920x1080`).

---

## 3. Archivos Modificados / Creados

- [TutorialUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/TutorialUI.cs): `TopClearOffset()` y `BottomClearOffset()` para respetar `TopBar` y `actionDock` incluso cuando `tutorialCanvas.scaleFactor < 1f`.
- [TutorialUiEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/TutorialUiEditModeTests.cs): suite EditMode con `MockSaveManager`, sin `DontDestroyOnLoad`, sin `while`, y acceso por reflexión a miembros privados.

---

## 4. Verificación

- `python Reports/Dispatch/precompila.py` ejecutado tras los últimos cambios:
  - `Assembly-CSharp: 0 errores (7 archivos nuevos)`
  - `Assembly-CSharp-Editor: 0 errores (153 archivos nuevos)`
  - `Jugador-PC: 0 errores (7 archivos nuevos)`
  - `Jugador-Android: 0 errores (7 archivos nuevos)`
- **Nota**: No se ejecutó Unity ni el runner de pruebas EditMode en Unity (prohibido por instrucción de tarea); la verificación de la nueva suite se realizó mediante compilación con `precompila.py` e inspección estática.
