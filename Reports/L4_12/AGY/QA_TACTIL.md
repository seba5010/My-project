# QA_TACTIL — Auditoría y Corrección de Controles Táctiles Móviles

## Resumen de Revisión
Se auditaron los controles táctiles móviles del restaurante conforme a las reglas **R28**, **R32** y **R36** de `AGENTS.md` en:
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`
- `Assets/_Projet/Scripts/UI/VirtualJoystick.cs`
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
- `Assets/_Projet/Scripts/Input/CameraController2D.cs`
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`

---

## Lista de Bugs Encontrados y Corregidos

1. **Pellizco de zoom salta al levantar un dedo y volver a apoyar otro (New Input System / Legacy)**
   - **Archivo**: `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
   - **Causa**: En `HandleNewInputSystem()`, `prevNewInputPinchDistance` no se reiniciaba a `-1f` cuando `pressedCount < 2` (al levantar un dedo manteniendo el otro apoyado) ni cuando `pinchBlocked` era verdadero. Al apoyar un segundo dedo nuevamente, se calculaba un delta contra la distancia previa de un gesto anterior, generando un salto de zoom. En `HandleTouches()`, tampoco se omitía el frame `TouchPhase.Began` en pellizco de dos dedos.
   - **Corrección**: Se reinicia `prevNewInputPinchDistance = -1f` cuando `pinchBlocked` es verdadero o `pressedCount < 2`, y se omite el zoom en el frame `TouchPhase.Began` dentro de `HandleTouches()`.

2. **Joystick queda pegado moviendo al jugador al abrir el teléfono o la pausa**
   - **Archivo**: `Assets/_Projet/Scripts/Characters/PlayerController.cs`
   - **Causa**: `ResetMovementInputState()` limpiaba `moveInput`, `velocidadActual` e `isMoving`, pero no reiniciaba `touchMoveInput = Vector2.zero`. Si el jugador soltaba el dedo mientras el teléfono o la pausa bloqueaban el mundo (`UIInputFocusGuard.BlocksWorldMovementAndCamera`), al cerrar el modal `ReadMovementInput()` volvía a leer el valor residual de `touchMoveInput`.
   - **Corrección**: Se añadió `touchMoveInput = Vector2.zero;` dentro de `ResetMovementInputState()`.

3. **Estado visual e interno del joystick en `MobileTouchControlsUI` no se reinicia al desactivarse o bloquearse**
   - **Archivo**: `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`
   - **Causa**: Faltaban `OnDisable()` y `Update()` para limpiar `inputVector`, la posición del knob y `PlayerController.touchMoveInput` cuando el objeto se desactiva o cuando `UIInputFocusGuard.BlocksWorldMovementAndCamera` pasa a `true`. Además, `OnEnable()` no reforzaba la ocultación en PC.
   - **Corrección**: Se añadieron `OnEnable()` (oculta si `!IsMobilePlatform()`), `OnDisable()` (`ResetJoystickState()`) y `Update()` (reinicia el joystick si `BlocksWorldMovementAndCamera` está activo y hay desplazamiento pendiente).

4. **`VirtualJoystick` legado sin guardia de plataforma PC ni reinicio ante bloqueo/pausa**
   - **Archivo**: `Assets/_Projet/Scripts/UI/VirtualJoystick.cs`
   - **Causa**: `VirtualJoystick` no verificaba `MobileTouchControlsUI.IsMobilePlatform()` en `Awake()`/`OnEnable()`, no bloqueaba entradas cuando `UIInputFocusGuard.BlocksWorldMovementAndCamera` estaba activo, y no reiniciaba el estado al deshabilitarse o perder foco.
   - **Corrección**: Se añadió la desactivación automática en PC (`!MobileTouchControlsUI.IsMobilePlatform()`), la guardia `UIInputFocusGuard.BlocksWorldMovementAndCamera` en `OnPointerDown`/`OnDrag`/`Update`, y el reinicio centralizado `ResetJoystick()` en `OnDisable`, `OnPointerUp`, `OnApplicationFocus(false)` y `OnApplicationPause(true)`.

### Puntos Verificados sin Bug Adicional
- **Toque que empieza sobre UI no mueve la cámara (R32)**: `TouchInputManager.ProcessSingleTouch` marca `touchStartedOnUI` en `TouchPhase.Began` usando `IsTouchOverUI` y bloquea el paneo y el pellizco si el toque inició sobre UI.
- **Botón de acción interactúa una sola vez por toque**: `MobileTouchControlsUI` registra un único listener en `actionButton.onClick` dentro de `BuildUIIfMissing()` y `TouchInputManager` ignora los toques sobre UI.
- **Cámara acotada a edificio y habitaciones desbloqueadas**: `CameraController2D.SetupInteriorFollowCamera`, `RefreshInteriorRoomBounds` y `PosicionAcotada` mantienen el encuadre dentro de `baseMinBounds`/`baseMaxBounds` más las habitaciones `RestaurantExpansionRoom` con `IsUnlocked == true`.
- **Reactivación tras pausa o teléfono**: `PauseMenuUI.Resume()` y `PhoneUIController.ForceClosePhone()` liberan `UIInputFocusGuard.BlocksWorldMovementAndCamera` y `Time.timeScale = 1f`.

---

## Archivos Cambiados
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`
- `Assets/_Projet/Scripts/UI/VirtualJoystick.cs`
- `Assets/_Projet/Scripts/Core/Editor/TactilEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/QA_TACTIL.md` (nuevo)

---

## Pruebas Agregadas (`Assets/_Projet/Scripts/Core/Editor/TactilEditModeTests.cs`)
1. `ControlesTactiles_EnPC_QuedanDesactivados`: Verifica que `MobileTouchControlsUI` y `VirtualJoystick` quedan desactivados cuando `simulateMobileInEditor == false`.
2. `ToqueQueEmpiezaSobreUI_NoMueveLaCamara_R32`: Verifica que un toque iniciado sobre UI no mueve `CameraController2D.TargetPosition` al arrastrar fuera.
3. `PellizcoZoom_AlLevantarUnDedo_NoSaltaNiInvierte`: Verifica el reinicio de `prevNewInputPinchDistance` y la respuesta monotónica de `CameraController2D.Zoom`.
4. `Joystick_AlAbrirTelefonoOPausa_SeReiniciaYNoQuedaPegado`: Verifica que al pausar, `MobileTouchControlsUI` y `PlayerController.touchMoveInput` vuelven a cero y el jugador no camina solo al reanudar.
5. `BotonDeAccion_SoloTieneUnListenerDeClic`: Verifica que `MobileActionButton` no se duplica ni acumula listeners persistentes.
6. `Camara_NoSaleDeLimitesDelEdificio_YExpandeSoloHabitacionesDesbloqueadas`: Verifica que `CameraController2D` acota el pan al edificio base, ignora habitaciones bloqueadas y expande límites al desbloquearlas.
7. `Controles_SeReactivanAlVolverDeTelefonoYPausa`: Verifica que `BlocksWorldMovementAndCamera` y `Time.timeScale` se restauran tras cerrar teléfono y pausa, y el joystick vuelve a responder.

*Nota: No se ejecutó Unity ni comandos de terminal por restricción explícita de la tarea.*
