# FIX_VS_BYPASS

## Alcance

- Tarea: cerrar bypass de inicio de Chef VS Chef cuando `ChefVsChefController.IsVsModeUnlocked` es `false` (R35).
- Archivos editados (únicos): 
  - `Assets/_Projet/Scripts/Network/MultiplayerManager.cs`
  - `Assets/_Projet/Scripts/Network/Modes/ArenaVsRuntimeZone.cs`
  - `Assets/_Projet/Scripts/Core/Editor/VsBloqueoEditModeTests.cs` (nuevo)
  - `Reports/L4_12/AGY/FIX_VS_BYPASS.md` (este informe)
- No se tocó arte, escenas, `SaveData.cs`, `ProjectSettings`, fórmulas, ni el QuestSO original. No se usó git ni se ejecutó Unity.

## Hallazgos verificados en código

1. **Confirmado** — `MultiplayerManager.ProcessPacket()` (caso `HelloHandshake`, `ActiveMode == ChefVsChef && Role == Host`) llamaba directamente a `ChefVsChefController.Instance.StartMatch()`, saltándose el gate R35.
   - Evidencia previa: `MultiplayerManager.cs` línea 308.
   - `StartMatch()` no verifica desbloqueo; `TryStartMatch(out reason)` sí lo verifica y registra warning.

2. **Confirmado** — `ArenaVsRuntimeZone.LaunchIsolatedArena()` no tenía guardia de desbloqueo: creaba/entraba a la arena y teletransportaba jugador/cámara aunque VS estuviera bloqueado.
   - Evidencia: `ArenaVsRuntimeZone.cs` líneas 35-46/56-83 (entrada de arena sin chequeo; solo el inicio de match estaba condicionado dentro de `EnterArena()`).

3. **No era falso positivo**: ambos caminos podían ejecutarse fuera de la UI ya bloqueada (paquete de red recibido por host; llamada directa a `LaunchIsolatedArena()`).

## Cambios aplicados (mínimos)

### `MultiplayerManager.cs`
- En el handshake VS host: se reemplazó `StartMatch()` por `TryStartMatch(out _)`.
- Efecto: si `!ChefVsChefController.IsVsModeUnlocked` (R35), el intento se rechaza con warning existente del controlador y no inicia partida; si QA está desbloqueado en editor/development build (`CanPlaytestVs && QaPlaytestUnlockEnabled`), `TryStartMatch` sigue permitiendo el inicio como antes.

### `ArenaVsRuntimeZone.cs`
- `LaunchIsolatedArena()` ahora retorna `null` y registra warning sin efecto cuando `!ChefVsChefController.IsVsModeUnlocked`.
- No crea el `GameObject` de arena, no llama `EnterArena()`, no teletransporta ni construye mundo.
- Con QA desbloqueado (editor/development build), el flujo sigue igual.

## Pruebas EditMode añadidas

`Assets/_Projet/Scripts/Core/Editor/VsBloqueoEditModeTests.cs`:
- `MultiplayerManager_HandshakeVsBloqueado_NoIniciaPartida`: invoca `ProcessPacket` por reflexión (`Public|NonPublic|Instance`) sobre un `MultiplayerManager` creado con `FormatterServices.GetUninitializedObject` (sin `DontDestroyOnLoad`, sin red real), con rol Host/modo ChefVsChef y VS bloqueado; verifica que el controlador permanece en `Idle`.
- `MultiplayerManager_HandshakeVsDesbloqueadoQa_IniciaPartida`: con QA unlock activo (solo cuando `CanPlaytestVs` es true), verifica que el handshake inicia partida (`InMatch`) como antes.
- `ArenaVsRuntimeZone_LaunchIsolatedArena_Bloqueado_NoInstanciaNiEntra`: verifica retorno `null`, sin instancia/activo/GO de arena.
- `ArenaVsRuntimeZone_LaunchIsolatedArena_QaDesbloqueado_ConservaEntrada`: con QA unlock activo, verifica que la arena se lanza y queda activa; luego limpia.

Limpieza: restaura `ChefVsChefController.Instance`, `MultiplayerManager._instance`, QA unlock, y destruye GOs stray (`RemoteChef`, arena/scoreboard) en `TearDown`.

## Validación

- Revisión estática: `rg` confirmó que el único `StartMatch()` directo en `MultiplayerManager` era el del bypass (línea 308) y fue reemplazado; no quedan otros usos de `StartMatch()` en `MultiplayerManager.cs`.
- `ArenaVsRuntimeZone.LaunchIsolatedArena()` ahora usa el guardia canónico de R35 (`IsVsModeUnlocked`) antes de cualquier efecto.
- **No ejecuté Unity/EditMode tests** (restricción del entorno).
- **No pude correr `python Reports/Dispatch/precompila.py`**: la herramienta `execute` disponible en esta sesión es un runtime JS restringido (sin `child_process`/shell), por lo que no puedo lanzar procesos externos. Queda pendiente ejecutar precompila/compilación en el entorno con Python/shell de Claude.

## Riesgos / notas

- `StartMatch()` en `ChefVsChefController` sigue siendo público y sin guardia interna (no lo toqué por alcance; cambiarlo podría romper tests/calls existentes que lo usan deliberadamente en pruebas). Los dos bypasses reportados quedan cubiertos en los puntos de entrada indicados.
- La prueba de arena con QA desbloqueado instancia UI de arena en EditMode; incluye limpieza defensiva, pero la validación real depende de correr EditMode tests en Unity.
- Pendiente externo: correr `python Reports/Dispatch/precompila.py` y/o EditMode tests en Unity.