# QA_CAMARA_INTERIOR — Auditoría y Corrección de Cámara Interior (`02_Restaurant`)

**Fecha:** 2026-12-24  
**Reglas auditadas:** R37 (cámara interior en `02_Restaurant.unity`) y R32 (salvaguarda táctil sobre UI)  
**Archivos auditados:**
- `Assets/_Projet/Scripts/Input/CameraController2D.cs`
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
- `Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs`
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs` (referencia de bloqueo de modales)

---

## 1. Hallazgos por Punto de Verificación

### Cumplimiento R37 y R32
- **R37 (`CameraController2D.SetupInteriorFollowCamera` / `Start`)**: Configura `isFollowing = true`, `followOffset = Vector2.zero`, `dynamicRoomBounds = true`, `useCustomBounds = true`, `defaultZoom = 5.0f`, `minZoom = 3.5f`, `maxZoom = 7.5f`, y recalcula límites desde `baseMinBounds`/`baseMaxBounds` sumando `RestaurantExpansionRoom` desbloqueadas.
- **R32 (`TouchInputManager`)**: En `HandleTouches()`, `HandleNewInputSystem()` y `HandleMouseInput()`, los toques/clics iniciados sobre UI (`IsTouchOverUI` / `EventSystem.current.IsPointerOverGameObject`) marcan `touchStartedOnUI` / `mouseStartedOnUI` y bloquean `Pan()` y pinch `Zoom()`.

### Verificaciones (a)–(e)
- **a) Vista más ancha que el restaurante (móvil horizontal/vertical, PC 16:9):** `PosicionAcotada` verifica `if (minX > maxX)` y `if (minY > maxY)` para centrar en `(minBounds + maxBounds) * 0.5f` sin temblar entre límites.
- **b) Expansiones al comprar y al cargar partida:**
  - Al comprar: `ExpansionManager.UnlockExpansion` dispara `GameEvents.TriggerExpansionUnlocked(exp)` -> `RestaurantExpansionRoom.HandleExpansionUnlocked` aplica `ApplyLockState(true, notifyCamera: true)` -> `CameraController2D.RefreshInteriorRoomBounds()`.
  - Al cargar partida: `RestaurantExpansionRoom.Start()` consulta `ExpansionManager.Instance` y `SaveManager.ExistingInstance.CurrentSave.unlockedExpansions`; además `ExpansionManager.LoadFromSaveData` invoca `SyncSceneRoomsAndCamera()`, actualizando los límites de `CameraController2D`.
- **c) Zoom (pellizco/rueda) y límites — BUG CONFIRMADO Y CORREGIDO:**
  - **Bug encontrado en `CameraController2D.cs`:**
    1. `ClampPosition()` invocaba `PosicionAcotada(targetPosition)`, la cual leía `targetCamera.orthographicSize` (el tamaño previo antes de interpolar) en lugar de `targetZoom`. Al hacer zoom out con `isFollowing == false` cerca de un borde, `targetPosition` quedaba anclado al límite del zoom anterior.
    2. `LateUpdate()` interpolaba `orthographicSize` después de `ClampPosition()` y solo aplicaba `PosicionAcotada(transform.position)` cuando `enVicuna` era verdadero, omitiendo `useCustomBounds` (`02_Restaurant`).
  - **Corrección mínima aplicada en `CameraController2D.cs`:**
    1. `ClampPosition()` ahora acota usando `targetZoom` mediante `PosicionAcotada(targetPosition, targetZoom)`.
    2. En `LateUpdate()`, primero se interpola `targetCamera.orthographicSize`, luego se actualiza el seguimiento/clamp y finalmente se acota `transform.position` con `PosicionAcotada(transform.position)` cuando `enVicuna || useCustomBounds`.
- **d) Paneo manual vs seguimiento al jugador:** `Pan()` desactiva `isFollowing = false` para no pelear al soltar el dedo/ratón; `PlayerController` llama `ResumeFollowing()` al moverse y en PC `Espacio`/`C` también reanuda y centra.
- **e) Bloqueo con teléfono, cocina, inventario o pausa:** `CameraController2D.IsCameraInputBlocked` y `TouchInputManager.IsWorldGestureBlocked()` consultan `UIInputFocusGuard`, bloqueando `Pan()`, `Zoom()`, rueda del ratón y gestos táctiles cuando cualquiera de `PhoneUIController`, `CookStationUI`, `InventoryUI` o `PauseMenuUI` está abierto/activo.

---

## 2. Pruebas Agregadas y Verificación

- **Tests EditMode agregados:** `Assets/_Projet/Scripts/Core/Editor/CamaraInteriorEditModeTests.cs` (con `MockSaveManager`, sin `DontDestroyOnLoad`, sin `while` sin límite, restaurando campos estáticos reales en `TearDown` con `try/finally`).
- **Precompilación:** Verificado con `python Reports/Dispatch/precompila.py` (0 errores).
