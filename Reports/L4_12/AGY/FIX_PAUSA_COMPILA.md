# FIX_PAUSA_COMPILA — Informe de Corrección

## Resumen
Se corrigieron los errores de compilación en `Assets/_Projet/Scripts/Core/Editor/PausaOpcionesEditModeTests.cs` causados por el acceso directo a miembros `internal` de `Assembly-CSharp` (`CookStationUI.IsVisible` y `SceneAvailability.CanLoadForTests`) desde el ensamblado de pruebas del editor sin `InternalsVisibleTo`.

No se modificó ningún archivo de código de producción, arte, escenas, `SaveData`, ni `PauseMenuUI.cs`. No se ejecutó Unity ni comandos de terminal.

## Cambios Realizados

Archivo modificado: `Assets/_Projet/Scripts/Core/Editor/PausaOpcionesEditModeTests.cs`

1. **`SceneAvailability.CanLoadForTests` (`internal static System.Func<string, bool>` en `SceneAvailability.cs`)**:
   - Reemplazado por llamadas al helper de reflexión `SetStaticField(typeof(SceneAvailability), "CanLoadForTests", ...)` (con `BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly`) en:
     - `SetUp()` (línea 62): asigna `null`.
     - `TearDown()` (línea 83): asigna `null`.
     - `SaveAndReturnToMenu_WhenSceneUnavailable_ResetsStateAndOnDestroyReleasesPause()` (línea 370): asigna `(Func<string, bool>)(_ => false)`.

2. **`CookStationUI.IsVisible` (`internal static bool` en `CookStationUI.cs`)**:
   - Agregado el helper genérico `GetStaticProperty<T>(Type type, string propName)` usando `BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly` (líneas 397-409).
   - Reemplazado el acceso directo en `PauseOverOpenModals_ClosesCookInventoryAndBuildBeforeOpeningPause()` (líneas 283 y 290) por `GetStaticProperty<bool>(typeof(CookStationUI), "IsVisible")`.

## Verificación
- Revisión manual por lectura directa de las líneas modificadas en `Assets/_Projet/Scripts/Core/Editor/PausaOpcionesEditModeTests.cs` y de las declaraciones originales en `Assets/_Projet/Scripts/Core/SceneAvailability.cs` y `Assets/_Projet/Scripts/UI/CookStationUI.cs`.
- Compilación en Unity / ejecución de EditMode tests: **no ejecutada** (restricción explícita de no ejecutar Unity ni comandos de terminal).
