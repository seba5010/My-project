# FIX_PASS158 — Diagnóstico y Corrección de Fallas (Pasada 158)

## Resumen

Las dos fallas reportadas en `Reports/L4_12/pass158/fallas_detalle.txt` corresponden a **errores en las pruebas EditMode** (no a bugs de producción). No se modificó ningún archivo de producción (`TouchInputManager.cs`, `CameraController2D.cs`, `SceneAvailability.cs`, `SaveData.cs` ni `SaveManager.cs`), ni se ejecutaron comandos de terminal o Unity.

---

## Falla 1: `TactilEditModeTests.PellizcoZoom_AlLevantarUnDedo_NoSaltaNiInvierte`

- **Clasificación**: Error de la prueba (producción correcta).
- **Evidencia en producción**:
  - `Assets/_Projet/Scripts/Input/TouchInputManager.cs`:
    - Línea 269 (New Input System): `CameraController2D.Instance.Zoom((distance - prevNewInputPinchDistance) * pinchZoomSensitivity);` — al separar los dedos, `distance > prevNewInputPinchDistance`, por lo que `deltaZoom` es positivo.
    - Línea 422 (Legacy Input): `CameraController2D.Instance.Zoom((current - previous) * 0.1f);` — al separar los dedos, `current > previous`, por lo que `deltaZoom` es positivo.
  - `Assets/_Projet/Scripts/Input/CameraController2D.cs`:
    - Líneas 340–345 (`Zoom(float deltaZoom)`): `targetZoom = Mathf.Clamp(targetZoom - deltaZoom * zoomSpeed, minZoom, maxZoom);`. Con `deltaZoom > 0` y `zoomSpeed = 0.08f`, `targetZoom` **disminuye** (acerca la cámara reduciendo `orthographicSize`).
    - Líneas 90–91 (`Awake`): inicializa `targetZoom = targetCamera != null ? targetCamera.orthographicSize : defaultZoom;`.
- **Causa raíz en la prueba**:
  - En `Assets/_Projet/Scripts/Core/Editor/TactilEditModeTests.cs` líneas 200–217 (`CreateCameraController`), se crea `CameraController2D` en EditMode donde `Awake()` no se ejecuta automáticamente. Aunque se asigna `cam.orthographicSize = 5f` (línea 206), el campo privado `targetZoom` de `CameraController2D` quedaba en `0f`.
  - Al ejecutar `PellizcoZoom_AlLevantarUnDedo_NoSaltaNiInvierte` (líneas 278–281), `zoomAntes = camCtrl.TargetZoom` valía `0f`. Luego `camCtrl.Zoom(10f)` calculaba `Mathf.Clamp(0f - 10f * 0.08f, 3.5f, 12f) = 3.5f`, fallando `Assert.Less(camCtrl.TargetZoom, zoomAntes)` (`3.5f < 0f`).
- **Corrección aplicada**:
  - En `Assets/_Projet/Scripts/Core/Editor/TactilEditModeTests.cs` (en `CreateCameraController`, línea 214), se añadió `controller.SetZoom(cam.orthographicSize);` para inicializar `targetZoom` en `5f` en concordancia con la cámara de prueba.

---

## Falla 2: `PrologoFlujoEditModeTests.ContinuarPartidaExistente_ConPrologoCompletado_VaDirectoARestaurante`

- **Clasificación**: Error de la prueba (producción correcta).
- **Evidencia en producción**:
  - `Assets/_Projet/Scripts/Core/SceneAvailability.cs` líneas 9–14 (`GetInitialGameplayScene`): devuelve `"03_Prologue"` si está disponible en Build Settings o `"02_Restaurant"` como fallback; se usa para el arranque inicial sin partida iniciada/completada.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs` líneas 1479–1493 (`GetTargetGameplayScene`):
    - Evalúa `bool started = currentSaveData != null && currentSaveData.hasStartedGame;` (línea 1482).
    - Si `(!started || !currentSaveData.prologueCompleted) && SceneAvailability.CanLoad("03_Prologue")` (línea 1489), devuelve `"03_Prologue"`; en caso contrario devuelve `"02_Restaurant"` (línea 1492).
    - En ejecución real, `SaveManager` mantiene el estado en su campo privado `currentSaveData`, y `PrologueController` marca `prologueCompleted = true` sobre `SaveManager.Instance.CurrentSave` (que apunta a `currentSaveData`).
- **Causa raíz en la prueba**:
  - En `Assets/_Projet/Scripts/Core/Editor/PrologoFlujoEditModeTests.cs` líneas 23–39, `MockSaveManager` hereda de `SaveManager` y sobreescribe las propiedades `CurrentSave` y `SaveData` devolviendo su propio campo `MockData`, pero nunca inicializaba el campo privado `currentSaveData` de la clase base `SaveManager`.
  - Al llamar `mockSave.GetTargetGameplayScene()` en la línea 263, `SaveManager.GetTargetGameplayScene()` leía `currentSaveData` (`null`), por lo que `started` resultaba `false` y la condición `!started || !currentSaveData.prologueCompleted` devolvía `"03_Prologue"` en lugar de `"02_Restaurant"`.
- **Corrección aplicada**:
  - En `Assets/_Projet/Scripts/Core/Editor/PrologoFlujoEditModeTests.cs` (`SetUp`, línea 64), se añadió `SetFieldInHierarchy(mockSave, "currentSaveData", mockSave.MockData);` usando el helper ya existente en el archivo para que `SaveManager.currentSaveData` apunte a la misma instancia `MockData` configurada por las pruebas.
