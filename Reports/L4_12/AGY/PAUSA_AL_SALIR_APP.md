# PAUSA_AL_SALIR_APP

## Resumen
Se implementó auto-pausa al perder foco / ir a segundo plano en `02_Restaurant`, para evitar que al volver de Android (cambio de app o pantalla apagada) los clientes hayan perdido paciencia durante el tiempo real.

## Archivos tocados (únicos)
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/Core/Editor/PausaAlSalirAppEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/PAUSA_AL_SALIR_APP.md` (este informe)

No se tocó: `CustomerController`, `WorkerController`, arte, escenas, `SaveData`, fórmulas de precios/tiempos, ni `QuestSO`.

## Implementación
- En `PauseMenuUI` se agregaron handlers Unity:
  - `OnApplicationPause(bool pauseStatus)`: si la app entra en pausa (`true`), intenta auto-pausar.
  - `OnApplicationFocus(bool hasFocus)`: si pierde foco (`false`), intenta auto-pausar.
- Ambos delegan en `TryAutoPauseForAppInterruption()`, que evalúa la política y solo llama `Pause()` cuando corresponde.
- La decisión se extrajo a método público testeable:
  - `PauseMenuUI.ShouldAutoPauseOnAppInterruption(appLostFocusOrPaused, activeSceneName, alreadyPaused, timeAlreadyPaused, isEditorRuntime, allowInEditor)`
- Condiciones para abrir pausa:
  - hay interrupción real (`appLostFocusOrPaused == true`);
  - la escena activa es exactamente `02_Restaurant`;
  - no hay pausa ya abierta (`alreadyPaused == false`);
  - no hay otro modal/estado que ya pausó el tiempo (`timeAlreadyPaused == false`, proxy de "modal que pause");
  - en Editor no se dispara por defecto al cambiar de ventana (`Application.isEditor`), salvo opción serializada.
- Opción serializada: `[SerializeField] private bool autoPauseOnEditorFocusLoss = false;` en `PauseMenuUI`.
- Al regresar a la app no se reanuda automáticamente: `Pause()` deja el modal visible y `Time.timeScale = 0f`; el jugador elige continuar (comportamiento existente de `Resume()`).

## Por qué no afecta menú/intro/editor
- `PauseMenuUI` solo se autoinstala en `02_Restaurant` y `05_Vicuna` (`TryCreateForScene`).
- La política además exige `activeSceneName == "02_Restaurant"`, por lo que no abre en menú (`01_MainMenu`), intro (`03_Prologue`) ni ciudad.
- En Editor, el guard `isEditorRuntime && !allowInEditor` evita pausas al cambiar de ventana durante pruebas.

## Prueba EditMode
Archivo: `Assets/_Projet/Scripts/Core/Editor/PausaAlSalirAppEditModeTests.cs` (`Category("PAUSA_AL_SALIR_APP")`).

Casos cubiertos:
- pierde foco + escena restaurante + sin modal => abre pausa (`true`);
- pierde foco + menú principal => no abre (`false`);
- ya pausado => no reabre (`false`);
- otro modal ya pausó el tiempo (`timeScale` detenido) => no abre (`false`);
- foco perdido en Editor con opción por defecto => no abre (`false`);
- foco perdido en Editor con opción serializada habilitada => abre (`true`);
- señal de resume (recuperar foco/app) => no abre (`false`);
- intro/prólogo => no abre (`false`).

## Verificación
- **No ejecuté Unity** (restricción del entorno/tarea).
- **No ejecuté `python Reports/Dispatch/precompila.py`** porque este entorno de agente no expone herramienta de shell para correr comandos; el comando queda pendiente para Claude/Antigravity:
  - `python Reports/Dispatch/precompila.py`
  - Criterio esperado: `0 errores en 4 configuraciones`.
- Revisión estática manual: el cambio es mínimo (2 handlers + 1 método puro + 1 campo serializado), usa APIs ya presentes (`Pause()`, `IsPaused`, `Time.timeScale`, `Application.isEditor`, `SceneManager`), sin cambios de firmas públicas existentes ni dependencias nuevas.

## Notas / riesgos
- La política usa `timeAlreadyPaused` como proxy de "modal que pause". Esto evita pisar otros estados de pausa; si en el futuro existe un modal que deba convivir con pausa especial, revisar esta condición.
- `OnApplicationFocus(false)` puede dispararse en Android junto con `OnApplicationPause(true)`; es idempotente porque `Pause()` retorna si ya está pausada.
- No se agregó auto-reanudado al volver: intencional, para que el jugador vea la pausa y continúe manualmente.
- No se modificó `CustomerController` ni `WorkerController` (hay trabajo paralelo de Antigravity).
- No se hicieron commits/push ni cambios fuera de los archivos listados arriba.
