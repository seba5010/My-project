# FIX_PASS97_A — Cámara, Táctil y Gamepad (Pasada 97)

## Resumen de Causa Raíz

Las 14 fallas asignadas de `Reports/L4_12/pass97/FALLAS.txt` se originaron por tres causas concretas:

1. **Efecto secundario de instanciación automática en `UIInputFocusGuard.IsModalBlockingWorld` (9 fallas de cámara/táctil y 1 de pausa)**:
   - `UIInputFocusGuard.IsModalBlockingWorld` consultaba directamente `CropSelectionUI.Instance` (además de `InventoryUI.Instance`, `RecipeMasteryUI.Instance`, `VendorUI.Instance`, `MarketUI.Instance` y `CraftingUI.Instance`).
   - El getter `CropSelectionUI.Instance` (`Assets/_Projet/Scripts/UI/CropSelectionUI.cs:25-39`), al encontrar `_instance == null` y detectar cualquier `Canvas` activo en la escena, **instanciaba automáticamente** `CropSelectionModal_Auto` dejando `IsOpen == true`.
   - Asimismo, los getters de `InventoryUI.Instance`, `RecipeMasteryUI.Instance`, `VendorUI.Instance`, `MarketUI.Instance` y `CraftingUI.Instance` ejecutaban `Object.FindAnyObjectByType<T>(FindObjectsInactive.Include)`, pudiendo capturar objetos huérfanos de pruebas previas.
   - Al quedar `IsModalBlockingWorld == true` (y por tanto `BlocksWorldMovementAndCamera == true`), `CameraController2D.Pan()`, `CameraController2D.Zoom()` y `MobileTouchControlsUI.HandleJoystickDown/Drag()` quedaban bloqueados en las pruebas antiguas y nuevas.

2. **Asignación de singletons por propiedad de solo lectura en `QaGamepadEditModeTests.SetStaticMember` (6 fallas en cuerpo/TearDown)**:
   - `PhoneUIController.Instance` (`Assets/_Projet/Scripts/UI/PhoneUIController.cs:38-54`) es una propiedad de solo lectura respaldada por `private static PhoneUIController active;`.
   - `QaGamepadEditModeTests.SetStaticMember` llamaba `prop.SetValue(null, value)` sin verificar `prop.CanWrite`, lanzando `System.ArgumentException: Set Method not found for 'Instance'` en `PhoneUIController_TogglePhone_OpensAndCloses_AndBlocksWorldWhenOpen` y en `TearDown()` de los 6 tests.

3. **Registro de `EventSystem` en EditMode en `QaGamepadEditModeTests.EnsureEventSystem` (3 fallas de selección de botón inicial)**:
   - `EnsureEventSystem()` asignaba `EventSystem.current = esGo.GetComponent<EventSystem>()` sin registrar el componente en `EventSystem.m_EventSystems` (en EditMode `EventSystem.OnEnable()` no se ejecuta).
   - Unity rechazaba la asignación (`Failed setting EventSystem.current to unknown EventSystem`), dejando `EventSystem.current == null` y haciendo que `UIInputFocusGuard.EnsureModalSelection` devolviera `null`.

---

## Detalle por Falla y Arreglo

1. **`MobileAndCameraQualityEditModeTests.T03_CameraController_RelativeZoom_AppliesZoomSpeedAndClamps`**
   - **Causa**: `CameraController2D.Zoom()` retornaba temprano porque `IsCameraInputBlocked` (`UIInputFocusGuard.BlocksWorldMovementAndCamera`) era `true` por `CropSelectionModal_Auto` / singletons con `FindAnyObjectByType`.
   - **Arreglo**: `UIInputFocusGuard.IsModalBlockingWorld` ahora lee el campo estático `_instance` ya registrado mediante `GetExistingSingleton<T>` sin invocar getters con efectos secundarios ni instanciar modales. Prueba intacta.

2. **`MobileAndCameraQualityEditModeTests.T04_CameraController_Pan_UncouplesTracking_AndClampsWithinWorldBounds`**
   - **Causa**: `CameraController2D.Pan()` retornaba temprano por el mismo bloqueo en `UIInputFocusGuard.IsModalBlockingWorld`.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Prueba intacta.

3. **`MobileLayoutEditModeTests.TouchStartedOnWorld_At20x9_PansCamera`**
   - **Causa**: `TouchInputManager.ProcessSingleTouch` llamaba a `CameraController2D.Instance.Pan()`, bloqueado por `UIInputFocusGuard.IsModalBlockingWorld`.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Prueba intacta.

4. **`MobilePassL403EditModeTests.R32_TouchInputManager_TouchStartedOnWorld_PansCameraNormally`**
   - **Causa**: `TouchInputManager.ProcessSingleTouch` llamaba a `CameraController2D.Instance.Pan()`, bloqueado por `UIInputFocusGuard.IsModalBlockingWorld`.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Prueba intacta.

5. **`QaTactilEditModeTests.UIInputFocusGuard_AllowsBuilding_BlocksOpenPhone`**
   - **Causa**: `UIInputFocusGuard.BlocksWorldMovementAndCamera` ya era `true` al iniciar el test por la fuga previa de `CropSelectionModal_Auto`/modales.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Se mantiene intacta la regla de cámara libre en construcción y bloqueo con teléfono abierto. Prueba intacta.

6. **`QaTactilEditModeTests.CameraController2D_AllowsConstructionPanAndZoom_BlocksOpenPhone`**
   - **Causa**: `Pan()` y `Zoom()` en modo construcción quedaban bloqueados por `IsModalBlockingWorld`.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Prueba intacta.

7. **`QaTactilEditModeTests.MobileTouchControlsUI_AllowsConstructionJoystick_ResetsWithPhone`**
   - **Causa**: `MobileTouchControlsUI.EnsureInstalled(canvas)` creaba `QATactil_Canvas`, lo que disparaba la creación de `CropSelectionModal_Auto` al evaluar `UIInputFocusGuard.BlocksWorldMovementAndCamera` dentro de `HandleJoystickDown`/`HandleJoystickDrag`.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Prueba intacta.

8. **`RevMesasSillasEditModeTests.T13_BuildTouch_PanCancelAndUIKeepSelection_DragAndTapPlaceOnce`**
   - **Causa**: `TouchInputManager.ProcessSingleTouch` llamaba a `CameraController2D.Instance.Pan()`, bloqueado por `UIInputFocusGuard.IsModalBlockingWorld`.
   - **Arreglo**: Mismo arreglo en `UIInputFocusGuard.cs`. Prueba intacta.

9. **`QaGamepadEditModeTests.StickDeadzone_EliminatesDriftAndRescalesActiveRange`**
   - **Causa**: Falla en `TearDown` por `SetStaticMember(typeof(PhoneUIController), "Instance", null)` (`Set Method not found for 'Instance'`).
   - **Arreglo**: `SetStaticMember` en `QaGamepadEditModeTests.cs` verifica `prop.CanWrite` y resuelve el campo de respaldo (`active` para `PhoneUIController.Instance`, `_instance` o `instance` para los demás).

10. **`QaGamepadEditModeTests.PlayerController_OnDisable_ResetsMovementInput_NoStuckWalkOnDisconnect`**
    - **Causa**: Falla en `TearDown` por `SetStaticMember` sobre `PhoneUIController.Instance`.
    - **Arreglo**: Mismo arreglo en `QaGamepadEditModeTests.SetStaticMember`.

11. **`QaGamepadEditModeTests.PhoneUIController_TogglePhone_OpensAndCloses_AndBlocksWorldWhenOpen`**
    - **Causa**: Falla en línea 195 y en `TearDown` por `SetStaticMember` sobre `PhoneUIController.Instance`.
    - **Arreglo**: Mismo arreglo en `QaGamepadEditModeTests.SetStaticMember`.

12. **`QaGamepadEditModeTests.PauseMenuUI_PauseAndResume_SetsInitialSelectionAndBlocksWorld`**
    - **Causa**: (a) `PauseMenuUI.BuildUI()` creaba `PauseCanvas`, disparando `CropSelectionModal_Auto` en `UIInputFocusGuard.IsModalBlockingWorld`; (b) `EnsureEventSystem()` no registraba el `EventSystem` en `m_EventSystems`; (c) `TearDown` fallaba en `SetStaticMember`.
    - **Arreglo**: `UIInputFocusGuard.cs` sin efectos secundarios + registro/limpieza de `EventSystem` en `QaGamepadEditModeTests.EnsureEventSystem()`/`TearDown()` + `SetStaticMember`.

13. **`QaGamepadEditModeTests.UIInputFocusGuard_BlocksWorldAndSelectsInitialButton_ForRestaurantModals`**
    - **Causa**: `EnsureEventSystem()` dejaba `EventSystem.current == null` al no registrarlo en `EventSystem.m_EventSystems`, por lo que `UIInputFocusGuard.EnsureModalSelection` devolvía `null`; además fallaba `TearDown`.
    - **Arreglo**: Registro en `EventSystem.m_EventSystems` en `QaGamepadEditModeTests.EnsureEventSystem()` + limpieza en `TearDown()` + `SetStaticMember`.

14. **`QaGamepadEditModeTests.HUDController_HandleGamepadModalInput_SelectsInitialButtonInOpenModal`**
    - **Causa**: `EnsureEventSystem()` dejaba `EventSystem.current == null`, impidiendo que `HandleGamepadModalInput()` seleccionara `InvFirstBtn_HUD`; además fallaba `TearDown`.
    - **Arreglo**: Registro en `EventSystem.m_EventSystems` en `QaGamepadEditModeTests.EnsureEventSystem()` + limpieza en `TearDown()` + `SetStaticMember`.

---

## Archivos Modificados

- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaGamepadEditModeTests.cs`
- `Reports/L4_12/AGY/FIX_PASS97_A.md`
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md`

## Verificación

- Balance de llaves (`{` / `}`): `PASS` en ambos archivos C# editados (`diff = 0`).
- Ejecución de Unity Test Runner: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
