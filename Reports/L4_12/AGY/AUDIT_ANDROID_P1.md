# Auditoría Android P1 — Sistemas de entrada, carpetas locales y guardado temporal

**Proyecto:** Villa del Chef  
**Ámbito:** `Assets/_Projet/Scripts` (excluyendo cualquier carpeta `Editor`)  
**Método:** inspección estática de texto (grep + lectura de líneas). Solo lectura. Sin ejecutar Unity. Sin modificar archivos.  
**Origen de requisitos:** `Reports/L4_12/AGY/AUDITORIA_ANDROID.md` (puntos P1).

---

## P1.1 — Uso simultáneo de UnityEngine.Input (viejo) y UnityEngine.InputSystem (nuevo)

Se detectaron **5 archivos fuera de Editor** que usan ambos sistemas en el mismo archivo. El sistema nuevo está protegido con `#if ENABLE_INPUT_SYSTEM` (define del paquete Input System, activo también en Android), **no** con `#if UNITY_EDITOR / UNITY_STANDALONE / Application.platform`. El sistema viejo no tiene guarda de plataforma en ninguno.

| Archivo:líneas | Uso viejo (`UnityEngine.Input`) | Uso nuevo (`UnityEngine.InputSystem`) | ¿Protegido con #if UNITY_EDITOR/STANDALONE/platform? |
|---|---|---|---|
| `Scripts/Input/TouchInputManager.cs`:60, 98, 367-370, 389-396, 515-614 | `Input.touchCount`, `Input.GetTouch`, `Input.GetMouseButton*`, `Input.mousePosition` | `:92, 110-113` `Touchscreen.current`, `Mouse.current` (dentro de `HandleNewInputSystem`) | Parcial: nuevo bajo `#if ENABLE_INPUT_SYSTEM` (89, 109); viejo **sin guarda** (97-106) |
| `Scripts/Characters/PlayerController.cs`:257, 339-340 | `Input.GetKeyDown`, `Input.GetAxisRaw` (este dentro de try/catch) | `:263-277, 310-335` `Gamepad.current`, `Keyboard.current` | Parcial: nuevo bajo `#if ENABLE_INPUT_SYSTEM` (262, 309); viejo **sin guarda** |
| `Scripts/Input/CameraController2D.cs`:181, 237 | `Input.GetKeyDown(KeyCode.Space/C)`, `Input.GetAxis("Mouse ScrollWheel")` (try/catch) | `:228-230` `Mouse.current` | Parcial: nuevo bajo `#if ENABLE_INPUT_SYSTEM` (227, 232); viejo **sin guarda** |
| `Scripts/Urban/BenchSitPoint.cs`:207-208, 220-222 | `Input.GetAxisRaw`, `Input.GetKeyDown` | `:178-185, 187-201, 232-233` `Keyboard.current`, `Gamepad.current` | Parcial: nuevo bajo `#if ENABLE_INPUT_SYSTEM` (177, 203, 231, 237); viejo **sin guarda** |
| `Scripts/UI/PauseMenuUI.cs`:114, 118, 134-135, 140 | `Input.GetKeyDown(KeyCode.H/JoystickButton5)`, `Input.GetKey/KeyDown` | `:116` `Gamepad.current?.rightShoulder` | Parcial: nuevo bajo `#if ENABLE_INPUT_SYSTEM / #else` (115-119); viejo **sin guarda** |

> Nota: la auditoría base citó solo `TouchInputManager.cs` y `PlayerController.cs`; la inspección directa añade `CameraController2D.cs`, `BenchSitPoint.cs` y `PauseMenuUI.cs`.

### Cambio mínimo propuesto (no aplicado)
En cada archivo, envolver el bloque de código del sistema **viejo** (`Input.*`) en:
```csharp
#if UNITY_STANDALONE || UNITY_EDITOR
    // llamadas a Input.* (teclado, ratón, joystick legacy)
#endif
```
y dejar el sistema nuevo (`UnityEngine.InputSystem.*`) como camino activo en Android/móvil, ya sea bajo `#if ENABLE_INPUT_SYSTEM` o sin guarda si el paquete Input System está incluido en el build de Android. No se propone cambiar `ENABLE_INPUT_SYSTEM` porque no es una guarda de plataforma.

---

## P1.2 — Apertura de carpetas locales (`Application.OpenURL` con `file://`)

| Archivo:línea | Código | ¿Protegido con #if UNITY_EDITOR/STANDALONE/platform? |
|---|---|---|
| `Scripts/Phone/CustomRadioManager.cs:642` | `Application.OpenURL("file://" + musicDirectoryPath.Replace('\\', '/'));` dentro de `OpenMusicFolder()` | **No.** El archivo no contiene `#if` (verificado). Solo guarda de runtime: `Directory.Exists(musicDirectoryPath)` (640). En Android `file://` a carpetas locales del SO no es aplicable de forma confiable. |

Otras `Application.OpenURL` fuera de Editor que **no** son `file://` (fuera de alcance estricto, se mencionan por completitud):
- `Scripts/Phone/SpotifyRemoteBridge.cs:76` → `spotify:`; `:81` → `https://open.spotify.com/`
- `Scripts/UI/PhoneUIController.MusicUnified.cs:585` → `uri.AbsoluteUri` solo tras validar esquema `https` y hosts autorizados (audius/ccmixter/openverse/creativecommons); no acepta `file://`.

Archivos `.radioelqui.bak` (respaldos, no activos) con `file://`: `CustomRadioManager.cs.radioelqui.bak:289`, `PhoneUIController.cs.radioelqui.bak:2223`. No se consideran scripts activos.

### Cambio mínimo propuesto (no aplicado)
Envolver la llamada en `CustomRadioManager.cs:642`:
```csharp
#if UNITY_STANDALONE || UNITY_EDITOR
    Application.OpenURL("file://" + musicDirectoryPath.Replace('\\', '/'));
#endif
```
y en Android no abrir carpetas del SO; ofrecer alternativa interna (listado de archivos desde `Application.persistentDataPath` o `Application.temporaryCachePath`, o no-op silencioso) para cumplir con almacenamiento aislado de Android.

---

## P1.3 — Alternativas de guardado temporal (`Path.GetTempPath`)

| Archivo:línea | Código | ¿Protegido con #if UNITY_EDITOR/STANDALONE/platform? |
|---|---|---|
| `Scripts/Save/SaveManager.cs:117` | `Path.GetTempPath()` como fallback de `Application.temporaryCachePath` (dentro de `if (Application.isBatchMode)`) | No es #if de plataforma; guarda de runtime `Application.isBatchMode` |
| `Scripts/Save/SaveManager.cs:126` | `Path.GetTempPath()` como fallback de `Application.persistentDataPath` | No. Solo `string.IsNullOrEmpty` |
| `Scripts/Save/SaveManager.cs:1010` | `Path.Combine(Path.GetTempPath(), SAVE_FILE_NAME)` (fallback final si `saveFilePath` vacío) | **No**, sin guarda |

Todos los demás `Path.GetTempPath` en el repositorio están bajo `Scripts/Core/Editor/` (tests de migración y recuperación) y quedan excluidos por el alcance de este informe.

### Cambio mínimo propuesto (no aplicado)
Sustituir `Path.GetTempPath()` por `Application.temporaryCachePath` / `Application.persistentDataPath` (APIs válidas en Android e IL2CPP), conservando el comportamiento de escritorio solo bajo:
```csharp
#if UNITY_STANDALONE || UNITY_EDITOR
    // Path.GetTempPath() solo en escritorio/editor
#endif
```
En Android, usar siempre `persistentDataPath` (guardado real) o `temporaryCachePath` (temporal), nunca `Path.GetTempPath`.

---

## Puntos P1 sin hallazgos fuera de Editor

| Punto | Resultado en `Assets/_Projet/Scripts` (sin Editor) |
|---|---|
| `System.Diagnostics.Process` | Solo `Scripts/Core/Editor/Protocol26Uat.cs:251` (dentro de Editor → excluido). **Ningún uso fuera de Editor.** |
| `EditorUtility` | 208 matches, todos bajo `Scripts/Core/Editor/`. **Ningún uso fuera de Editor.** |
| Rutas absolutas `C:/` o `D:/` | Solo `Scripts/Core/Editor/` (`GameplayEvidenceCaptureRunner.cs:29`, `TuliluffyEvidenceCaptureRunner.cs:25`, `Tools/*.py`). **Ninguno fuera de Editor.** |

---

## Conclusión

Los únicos riesgos P1 activos fuera de Editor son: (1) mezcla de sistemas de entrada viejos/nuevos en 5 archivos con guarda deficiente para Android, (2) `Application.OpenURL("file://...")` sin guarda de plataforma en `CustomRadioManager.cs:642`, y (3) `Path.GetTempPath()` como fallback de guardado en `SaveManager.cs` (líneas 117, 126, 1010). Los cambios mínimos propuestos son de envoltura con `#if UNITY_STANDALONE || UNITY_EDITOR` y sustitución por APIs de almacenamiento de Unity válidas en Android. **No se modificó ningún archivo.**
