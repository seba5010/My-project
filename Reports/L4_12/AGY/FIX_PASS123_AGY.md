# FIX_PASS123_AGY — Corrección de 7 fallas EditMode de pasada Unity 123

## Resumen
Se corrigieron las 7 pruebas EditMode asignadas de la pasada Unity 123 (`Reports/L4_12/pass123/fallas_detalle.txt`) sin tocar otras pruebas, arte, escenas, `SaveData`, fórmulas de economía ni ejecutar Unity.

## Cambios realizados

1. **`FixTactilEditModeTests` (6 casos)** — [FixTactilEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/FixTactilEditModeTests.cs#L227-L256)
   - **Causa raíz**: `PhoneUIController.Instance` ([PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs#L38-L52)) es una propiedad de solo lectura (`get`) respaldada por el campo estático privado `active`, por lo que `SetStaticProperty` fallaba con `System.ArgumentException: Set Method not found for 'Instance'` tanto en los tests como en `TearDown`.
   - **Solución**: Se actualizó `SetStaticProperty` para verificar `prop.GetSetMethod(true) != null` antes de invocar `SetValue`, y en caso contrario buscar y asignar el campo backing estático (`<{name}>k__BackingField`, `active`, `_instance`, `instance`, `name`) con `BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic`.
   - **Casos cubiertos**:
     - `CameraController2D_HandleMouseWheelZoom_BlockedWhenPhoneOpen`
     - `MobileTouchControlsUI_HiddenOnPC_R28`
     - `MobileTouchControlsUI_OnApplicationFocusFalse_AndPauseTrue_ResetsJoystickAndPlayerInput`
     - `PlayerController_TryInteractWithNearby_BlockedWhenPhoneOpen`
     - `TouchInputManager_HandleTap_BlockedWhenPhoneOpen`
     - `TouchInputManager_OnApplicationFocusFalse_AndPauseTrue_ResetsTouchState`

2. **`AudioPausaEditModeTests.DuplicateAudioManager_OnSharedObject_DisarmsDuplicateSources` (1 caso)** — [AudioManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/AudioManager.cs#L140-L150)
   - **Causa raíz**: `AudioManager.Awake()` llamaba a `Destroy(this)` / `Destroy(gameObject)` sin distinguir si se ejecutaba fuera de Play Mode, generando el log de error de Unity en EditMode (`Destroy may not be called from edit mode! Use DestroyImmediate instead.`).
   - **Solución**: Cambio mínimo en `AudioManager.Awake()` para usar `DestroyImmediate(...)` cuando `Application.isPlaying` es `false` y mantener `Destroy(...)` cuando `Application.isPlaying` es `true`, sin alterar el comportamiento en juego.

## Verificación
- Se ejecutó `python Reports/Dispatch/precompila.py` tras los últimos cambios:
  - `Assembly-CSharp`: 0 errores
  - `Assembly-CSharp-Editor`: 0 errores
  - `Jugador-PC`: 0 errores
  - `Jugador-Android`: 0 errores
  - Código de salida: `0`.
