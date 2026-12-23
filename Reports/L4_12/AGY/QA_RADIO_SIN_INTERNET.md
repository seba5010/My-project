# QA_RADIO_SIN_INTERNET — Radio Elqui (Villa del Chef)

Fecha: 2026-12-23
Ámbito: `Phone/CustomRadioManager.cs`, `Narrative/CustomRadioManager.cs`, `Phone/UnifiedMusicHub.cs`, `Phone/RadioElquiFederatedProviders.cs`, `Phone/MusicProviders/*`, `Phone/DeviceNowPlayingService.cs`, `Phone/PlaylistImportParser.cs`, `Managers/AudioManager.cs`, `UI/PauseMenuUI.cs`.

---

## 1. Hallazgos y Verificación por Escenario

### 1.1 Sin internet o internet lento (Audius, ccMixter, Openverse e iTunes)
- **Audius (`AudiusProvider.cs`)**: Timeout `15s` (`MusicSearchCoordinator` añade límite global de `30s`). En fallo o HTTP >= 400 aplica backoff exponencial en `RadioElquiFederatedProviders.HideFailedApi("audius", code)` (120s base, 300s para 429, máx. 1800s) y devuelve mensajes claros en español (`"Audius: sin conexión o tiempo de espera agotado."`, `"Audius: límite temporal de consultas."`, `"Audius: no disponible (HTTP ...)."`). No repite errores cada segundo.
- **ccMixter (`CcMixterProvider.cs`)**: Timeout `20s`, backoff en `RadioElquiFederatedProviders`, mensajes claros en español.
- **Openverse (`OpenverseProvider.cs`)**: Timeout `20s`, backoff en `RadioElquiFederatedProviders`, mensajes claros en español.
- **iTunes (`DeviceNowPlayingService.cs`) — CORREGIDO**:
  - **Problema detectado**: `FindGenre()` no tenía backoff ante fallos ni exponía mensaje de error en español cuando iTunes fallaba sin conexión o por timeout.
  - **Corrección mínima**: Se integró `RadioElquiFederatedProviders.CanQueryApi("itunes")` / `HideFailedApi("itunes", ...)` / `MarkApiSuccess("itunes")`, se añadió límite explícito de tiempo (`timeout = 4s` + deadline `5s`), y se expuso `LastError` con mensajes claros en español (`"iTunes: sin conexión o tiempo de espera agotado."`, `"iTunes: límite temporal de consultas."`, `"iTunes: no disponible (HTTP ...)."`), registrando un único `Debug.LogWarning` por ventana de backoff.

### 1.2 Sin archivos locales
- `CustomRadioManager.ScanTracks()` limpia `playlist`, maneja carpetas inexistentes o sin permisos sin lanzar excepciones y notifica `OnLibraryRescanned(0)`.
- `PlayTrack(0)`, `NextTrack()`, `PreviousTrack()` y `TogglePlayPause()` retornan de forma segura cuando `playlist.Count == 0`.
- `LocalMusicProvider.Search()` y `UnifiedMusicHub.ShowLocalLibrary()` reportan `"Biblioteca local: 0 coincidencias."` / `"0 archivos locales"` sin errores.

### 1.3 Archivo de música corrupto
- **Remoto**: `CustomRadioManager.LoadAndPlayRoutine()` valida `Content-Type` (rechaza HTML/texto), payload vacío y firma binaria real (`RadioElquiFederatedProviders.HasAudioSignature` para ID3/MPEG, OggS y RIFF/WAVE) antes de decodificar.
- **Local — CORREGIDO**:
  - **Problema detectado**: En rutas locales, `LoadAndPlayRoutine()` pasaba archivos de `0` bytes directo a `UnityWebRequestMultimedia.GetAudioClip` sin verificar tamaño ni envolver `DownloadHandlerAudioClip.GetContent` / validar `clip.samples > 0 && clip.length > 0f`.
  - **Corrección mínima**: Se valida `FileInfo.Length > 0` antes de decodificar (abortando con `"El archivo de audio está vacío o corrupto"`), se protege `GetContent` con `try/catch` y se descartan clips con `samples <= 0` o `length <= 0f`.
- `UnifiedMusicHub.OnPlaybackError` oculta la pista fallida temporalmente (`HideFailedTrack`, 300s) y avanza a la siguiente pista reproducible o finaliza la cola sin bucles ni spam en consola.

### 1.4 Pausa del juego y Segundo Plano en Android
- `PauseMenuUI.Pause()` / `ReleasePause()` y `AudioManager.SuspendAudioForBackground()` / `ResumeAudioFromBackground()` controlan dos banderas independientes en `Phone/CustomRadioManager`: `menuPaused` (`SetMenuPaused`) y `appSuspended` (`SetAppSuspended`).
- Como `radioSource.ignoreListenerPause = true`, la radio se silencia explícitamente con `ApplyPlaybackPause(true)` y solo se reanuda cuando **ambas** banderas (`menuPaused` y `appSuspended`) vuelven a `false` y el usuario no había pausado manualmente (`!isPaused`).
- Si una descarga termina mientras el juego está pausado o en segundo plano, `LoadAndPlayRoutine` espera (`while (menuPaused || appSuspended) yield return null;`) antes de iniciar la reproducción o restaurar BGM.

### 1.5 Cambio de escena (`03_Prologue` <-> `02_Restaurant`)
- Ni `03_Prologue.unity` ni `02_Restaurant.unity` serializan instancias previas de `CustomRadioManager` o `UnifiedMusicHub`; ambos se crean bajo `RadioElqui_Persistent` mediante `CustomRadioManager.EnsurePersistentInstance()` con `DontDestroyOnLoad`.
- Si aparece una instancia duplicada, `Awake()` ejecuta `Destroy(this)` antes de crear ningún `AudioSource`, evitando radios dobles.
- `AudioManager.Awake()` respeta `MusicBlocked` (`BlocksGameMusic`) al cargar una escena nueva para no superponer BGM sobre la radio activa.
- **AudioSource huérfano — CORREGIDO**:
  - **Problema detectado**: `Phone/CustomRadioManager.OnDestroy()` no detenía `radioSource` ni limpiaba `radioSource.clip` / `loadedClip` si se destruía el componente sin destruir el `GameObject`.
  - **Corrección mínima**: En `OnDestroy()`, cuando `Instance == this`, se detiene `radioSource`, se limpia `radioSource.clip = null` y se destruye `loadedClip`.
- `Narrative/CustomRadioManager.cs` no utiliza `AudioSource` (solo titulares narrativos en `SaveData.radioHeadlines`) y reenlaza `RestaurantOperatingManager` limpiamente en `SceneManager.sceneLoaded`.

### 1.6 Cumplimiento de Regla R29 (`AGENTS.md`)
- **Unquote simétrico (`PlaylistImportParser.cs`)**: Verificado. `Unquote()` comprueba `StartsWith("\"") && EndsWith("\"")` antes de recortar comillas exteriores, preservando comillas internas como `Grupo "Elqui"`. No hay llamadas a `Trim('"')` en `Phone/`.
- **Persistencia exclusiva en `RadioElqui/musica_usuario.json` — CORREGIDO**:
  - **Problema detectado**: `DeviceNowPlayingService.cs` persistía `DeviceMusicSettings` (preferencias y caché de géneros de iTunes) en `RadioElqui/musica_dispositivo.json` en lugar de `RadioElqui/musica_usuario.json`.
  - **Corrección mínima**:
    - `DeviceNowPlayingService.cs` ahora lee y escribe atómicamente la sección `"deviceMusic"` dentro de `Application.persistentDataPath/RadioElqui/musica_usuario.json` (con lectura de respaldo desde `musica_dispositivo.json` solo si aún no existe en `musica_usuario.json`).
    - `UnifiedMusicHub.Persist()` preserva la clave `"deviceMusic"` existente en `musica_usuario.json` al guardar la biblioteca, y `ReadLibrary()` (`JsonUtility.FromJson`) ignora campos adicionales de forma segura.
- **SaveData.cs**: Sin modificaciones; no almacena datos de usuario de Radio Elqui.

---

## 2. Archivos Modificados y Creados

1. `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs` — Persistencia en `RadioElqui/musica_usuario.json` (`deviceMusic`), backoff + deadline + `LastError` en español para iTunes.
2. `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs` — Preservación de `"deviceMusic"` al persistir `RadioElqui/musica_usuario.json`.
3. `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs` — Validación de archivos locales vacíos/corruptos y limpieza de `radioSource`/`loadedClip` en `OnDestroy()`.
4. `Assets/_Projet/Scripts/Core/Editor/QaRadioSinInternetEditModeTests.cs` — Nueva suite de pruebas EditMode (sin red real).
5. `Reports/L4_12/AGY/QA_RADIO_SIN_INTERNET.md` — Este informe.

*Nota: No se ejecutó Unity ni compilador externo por restricción explícita de la tarea.*
