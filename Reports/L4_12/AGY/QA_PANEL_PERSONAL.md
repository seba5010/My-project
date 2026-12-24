# QA_PANEL_PERSONAL — Informe de Auditoría y Correcciones

## 1. Alcance revisado
- Botón `PERSONAL` del HUD y su enlace en [HUDController.cs](Assets/_Projet/Scripts/UI/HUDController.cs) (`staffButton`, `CreateFallbackStaffButton`) y [RestaurantHUDPresentation.cs](Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs) (`LayoutButton`).
- Panel de personal [StaffMenuUI.cs](Assets/_Projet/Scripts/UI/StaffMenuUI.cs) (ficha de ayudante activo, cambio de uniforme `ChefBlack`/`ChefWhite`, selección/relevo de ayudante, retiro/despido, `CreateFallbackMenuUI`, overlays y cierre).
- Convivencia con teléfono ([PhoneUIController.cs](Assets/_Projet/Scripts/UI/PhoneUIController.cs), [PhoneUIController.Apps.cs](Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs)), modo construcción (`BuildManager`), cocina abierta (`CookStationUI`), pausa (`PauseMenuUI`), paneles hermanos del HUD (`InventoryUI`, `RecipeMasteryUI`, `OrderBoardUI`, `QuestUI`) y enrutador de Escape / Atrás en Android ([EscapeRouter.cs](Assets/_Projet/Scripts/UI/EscapeRouter.cs)).
- Ciclo de vida y liberación de reservas del trabajador al despedir o relevar ([WorkerManager.cs](Assets/_Projet/Scripts/Managers/WorkerManager.cs), [WorkerController.cs](Assets/_Projet/Scripts/Workers/WorkerController.cs)).

## 2. Bugs confirmados y correcciones mínimas aplicadas

1. **Falta de registro en `EscapeRouter` para Atrás en Android y robo de `ESC` en Pausa (`StaffMenuUI.cs`)**:
   - *Hallazgo*: `StaffMenuUI` no llamaba a `EscapeRouter.Register(this, Close)` al abrir ni `EscapeRouter.Unregister(this)` al cerrar/destruir, por lo que `EscapeRouter.HandleBackPress()` no cerraba el panel. Además, `StaffMenuUI.Update()` ejecutaba `EscapeRouter.TryConsume(EscapePriority.Panel, ...)` sin comprobar `PauseMenuUI.IsPaused`, pudiendo consumir `ESC` detrás del menú de pausa (`EscapePriority.Pause < EscapePriority.Panel`).
   - *Corrección*: Registro en `EscapeRouter.Register(this, Close)` en `Open()`, `EscapeRouter.Unregister(this)` en `Close()` y `OnDestroy()`, uso de `EscapeRouter.IsEscapePressedThisFrame()` y guarda `if (PauseMenuUI.IsPaused) return;` en `Update()`.

2. **Dos paneles abiertos a la vez / falta de exclusión mutua (`StaffMenuUI.cs`, `PhoneUIController.cs`)**:
   - *Hallazgo*: `StaffMenuUI.Open()` y `StaffMenuUI.CreateFallbackModal()` no verificaban si la pausa, la cocina (`CookStationUI`/`RecipeExperimentUI`), el teléfono, el modo construcción (`BuildManager.isBuildMode`), el tutorial o `HelperIntroDialogUI` estaban activos; tampoco cerraban paneles hermanos del HUD (`InventoryUI`, `RecipeMasteryUI`, `OrderBoardUI`, `QuestUI`) ni se cerraban al activar modo construcción o abrir el teléfono.
   - *Corrección*: Se añadió `IsBlockedFromOpening()` (usado en `CreateFallbackModal()` y `Open()`), `CloseSiblingHudPanels()` al abrir, suscripción a `GameEvents.OnBuildModeToggled` para cerrar el panel al entrar en modo construcción, y cierre de `StaffMenuUI.Instance` al abrir el teléfono en `PhoneUIController.TogglePhone()` y `PhoneUIController.OpenToView()`.

3. **Riesgo de bloqueo de clics del HUD al deshabilitar o duplicar el controlador (`StaffMenuUI.cs`)**:
   - *Hallazgo*: `OnDisable()` solo desactivaba `menuRoot` cuando `ownsMenuRoot == true` y no desregistraba de `EscapeRouter`; `Awake()` en instancias duplicadas destruía el `GameObject` sin desactivar previamente `menuRoot`/`backdropRoot`.
   - *Corrección*: `OnDisable()` ahora invoca `Close()`, y `Awake()` desactiva `menuRoot`/`backdropRoot` antes de destruir duplicados o inicializar.

4. **Textos truncados en `CreateFallbackMenuUI()` (`StaffMenuUI.cs`)**:
   - *Hallazgo*: `currentHelperStatusText` tenía `sizeDelta = (280, 50)` con `VerticalWrapMode.Truncate` por defecto, insuficiente para el mensaje de estado sin ayudante; los botones `Uniforme Negro`, `Uniforme Blanco` y `CAMBIAR/CONTRATAR AYUDANTE` tenían anchos ajustados sin `resizeTextForBestFit`.
   - *Corrección*: Se amplió `currentHelperStatusText` a `(310, 72)` con `VerticalWrapMode.Overflow`, se ensancharon los botones de uniforme (`145`) y cambio (`195`), y se activó `resizeTextForBestFit = true` (`minSize = 12`, `maxSize = ScaleFontSize(14)`) en `CreateButton`.

## 3. Verificaciones sin bug pendiente
- **Panel sin ayudante / R27**: `Open()` redirige a `OpenSelectionPanel()` cuando `ResolveCurrentHelper() == null`, `currentHelperPreview.enabled` se mantiene ligado a `sprite != null`, y `CharacterCardUI.Bind()` deshabilita `previewImage` si `sprite == null`.
- **Despido / `WorkerController` y reservas**: `OnDismissHelperClicked()` limpia `selectedHelperCharacterID` y llama `WorkerManager.Instance.ReconcileHelper()`, que invoca `DespawnWorker()` -> `worker.ReleaseReservations()` (liberando mesa, plato, comanda y tarea de cocina) y destruye el `WorkerController`.
- **Overlays y botón cerrar (sección 4.6.1)**: `backdropRoot` tiene `SetActive(false)` al cerrar y `closeBtn.transform.SetAsLastSibling()` se ejecuta al abrir y cambiar entre `OverviewPanel` y `SelectionPanel`.

## 4. Pruebas y compilación
- Se creó la suite EditMode [PanelPersonalEditModeTests.cs](Assets/_Projet/Scripts/Core/Editor/PanelPersonalEditModeTests.cs) (`Category("VDC_QA_PANEL_PERSONAL")`, sin `DontDestroyOnLoad`, con `MockSaveManager` y reflexión `Public|NonPublic|Instance`).
- Compilación validada con `python Reports/Dispatch/precompila.py` (ver resultado final tras la última edición).
