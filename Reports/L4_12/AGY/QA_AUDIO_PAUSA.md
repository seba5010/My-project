# QA_AUDIO_PAUSA — Auditoría de Audio, Radio Elqui y Pausa

## Alcance revisado
- `Assets/_Projet/Scripts/Managers/AudioManager.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs` (reproductor local, sin tocar `SpotifyRemoteBridge.cs` ni usar APIs de Spotify/YouTube; persistencia de radio intacta en `RadioElqui/musica_usuario.json`, R29)
- `Assets/_Projet/Scripts/Core/RuntimeLifecycle.cs` (`AppInterruption`)
- `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs` (lectura/escritura de volúmenes)

## Hallazgos de la revisión

### Bugs confirmados y corregidos (cambios mínimos)
1. **Fuentes de audio sin limpiar al destruir (`AudioManager.OnDestroy`)**:
   - `AudioManager.OnDestroy()` no detenía `musicSource` ni `sfxSource`, no limpiaba `musicSource.clip`, no detenía ni destruía `pitchedSfxSource` (creado dinámicamente en `PlaySFX(clip, volume, pitch)`), ni limpiaba `serviceSfxResourceCache`.
   - **Corrección en `AudioManager.cs`**: Se añadió `CleanupAudioSourcesOnDestroy()` llamado desde `OnDestroy()`, que detiene `musicSource` (limpiando `clip`) y `sfxSource` si no pertenecen al singleton activo, detiene y destruye `pitchedSfxSource` (`Destroy` en PlayMode / `DestroyImmediate` en EditMode) dejándolo en `null`, y limpia `serviceSfxResourceCache` cuando `_instance == this`.

2. **Fuentes duplicadas en objeto compartido al cambiar de escena (`AudioManager.Awake`, ej. `03_Prologue` -> `02_Restaurant`)**:
   - En `AudioManager.Awake()` (`else if (_instance != this)`), cuando `isSharedObject` es `true` (como `PrologueManagers` en `03_Prologue.unity`, que comparte GameObject con `SaveManager`), se llamaba `Destroy(this)` sin detener ni desarmar `musicSource`, `sfxSource` ni `pitchedSfxSource` propios del duplicado; y en objetos no compartidos `Destroy(gameObject)` es diferido al fin del frame.
   - **Corrección en `AudioManager.cs`**: Se añadió `StopOwnedDuplicateSources()` / `StopAndDisarmSource(...)` antes de `Destroy(this)` / `Destroy(gameObject)` para poner `playOnAwake = false`, `Stop()` y `clip = null` en las fuentes distintas a las del singleton activo.

3. **Guardia temprana en `AudioManager.PlayServiceSfx`**:
   - Aunque `PlaySFX` ya retornaba si `PlaybackPaused` era `true`, `PlayServiceSfx` ejecutaba `GetCachedServiceSfxResource` (`Resources.Load`) antes de invocar `PlaySFX`.
   - **Corrección en `AudioManager.cs`**: `if (PlaybackPaused) return;` al inicio de `PlayServiceSfx(ServiceSfx tipo)`.

4. **Instanciación innecesaria en `CustomRadioManager.PauseGameBGM`**:
   - `PauseGameBGM()` consultaba `AudioManager.Instance` (que crea un `GameObject("AudioManager")` si no existe) a diferencia de `ResumeGameBGM()`, que usa `AudioManager.ExistingInstance`.
   - **Corrección en `CustomRadioManager.cs`**: `PauseGameBGM()` ahora usa `AudioManager.ExistingInstance`.

### Comportamientos verificados sin bug en código
- **Música en pausa**: `PauseMenuUI.Pause()` activa `AudioManager.MenuPaused = true` (`AudioListener.pause = true`), llama `PauseMusic()` y `PauseSFX()`, y `MusicBlocked` bloquea `EnsureMusicPlaying()`, `PlayMusic()` y `ResumeMusic()`.
- **Radio al volver a la app estando en pausa**: `CustomRadioManager` separa `menuPaused` (`SetMenuPaused`) y `appSuspended` (`SetAppSuspended`), de modo que `SetAppSuspended(false)` no llama `ApplyPlaybackPause(false)` mientras `menuPaused` siga activo; `LoadAndPlayRoutine` espera `while (menuPaused || appSuspended) yield return null;` antes de reproducir, y `TogglePlayPause()` retorna si `menuPaused || appSuspended`.
- **Volumen al reanudar**: `ResumeMusic()`, `ResumeSFX()` y `ApplyPlaybackPause(false)` usan `UnPause()` sin restablecer `.volume` a `1f`; `PauseMenuUI.SyncVolumeControls()` sincroniza los deslizadores con `SetValueWithoutNotify`.
- **Auto-pausa al salir de la app**: `PauseMenuUI.ShouldAutoPauseOnAppInterruption` restringe la auto-pausa a `02_Restaurant` cuando no hay pausa previa y respeta `autoPauseOnEditorFocusLoss` en Editor.

## Pruebas EditMode agregadas
- Archivo: `Assets/_Projet/Scripts/Core/Editor/AudioPausaEditModeTests.cs` (categoría `QA_AUDIO_PAUSA`, con `MockSaveManager`, `EditModeStaticScope`, sin `DontDestroyOnLoad`, reflexión `Public|NonPublic|Instance` / `Static`, y `Assert.Ignore` en `Application.isBatchMode` para la prueba dependiente de hardware de audio):
  - `Pause_And_Resume_PreservesMusicVolumeAndBlocksPlaybackWhilePaused`
  - `Pause_And_Resume_HardwarePlayback_PreservesPositionAndStopsInPause`
  - `ServiceSfx_DoesNotPlayOrLoadResources_WhenMenuPausedOrAppSuspended`
  - `Radio_DoesNotResumeOnAppReturn_WhileMenuPaused`
  - `AppInterruption_BackgroundFirst_ThenMenuPause_KeepsRadioPausedOnForeground`
  - `DuplicateAudioManager_OnSharedObject_DisarmsDuplicateSources`
  - `OnDestroy_CleansUpAudioSources_IncludingPitchedSfxSource`

## Validación (`precompila.py`)
Comando ejecutado tras la edición final: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (126 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`

> Nota: No se ejecutó Unity (prohibido por instrucciones), por lo que las pruebas EditMode quedaron compiladas y pendientes de ejecución en el Test Runner de Unity.
