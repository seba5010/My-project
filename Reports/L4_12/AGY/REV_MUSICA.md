# Revisión — Música / afinidad / detección de dispositivo (Codex)

Revisión estática (sin Unity, sin ejecutar tests) del trabajo descrito en:
- `Reports/L4_12/AGY/MUSICA_AFINIDAD_COMENSALES.md`
- `Reports/L4_12/AGY/MUSICA_DISPOSITIVO_PC.md`

Código inspeccionado:
- `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs`
- `Assets/_Projet/Scripts/Phone/WindowsNowPlayingSource.cs`
- `Assets/_Projet/Scripts/Phone/DeviceNowPlaying.ps1`
- `Assets/_Projet/Scripts/Phone/MusicProviders/LocalTrackMetadata.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/LocalMusicProvider.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/AudiusProvider.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/CcMixterProvider.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/OpenverseProvider.cs`
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs` (puntos de integración: secuencia, IsAudible/IsLoading/IsPlaying, Update)
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs` (IsAudible/IsPlaying/IsLoading, carga remota/local)
- `Assets/_Projet/Scripts/Economy/MusicTasteTipPolicy.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` (diff + contexto actual alrededor de música)
- `Assets/_Projet/Scripts/Core/Editor/DeviceMusicBuildProcessor.cs`

## Hallazgos

### 1) [Media] Reacción musical se puede repetir al alternar Radio Elqui / música del dispositivo
- **Archivo/líneas:** `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:174-210` (especialmente `:188-201`), interacción con `Assets/_Projet/Scripts/Customers/CustomerController.cs:429-444`.
- **Qué ocurre:** En `Poll()`, cuando `RadioBusy` es `true` se fuerza `next = null` (`:188`) aunque no se haya leído el sistema. Si había una pista de dispositivo detectada, esto borra `key/track` y dispara `Changed` (`:190-203`). Al terminar la Radio Elqui, el siguiente sondeo vuelve a leer la misma canción, la trata como cambio (`key` pasó a `null`) y asigna un `PlaybackSequence` nuevo (`:197`).
- **Impacto:** `CustomerController.TrackMusicEnjoyment()` solo evita repetir reacción si `reactedPlayback == sequence` (`:441-443`); al cambiar la secuencia puede mostrar de nuevo el texto flotante "Le encanta..." para la misma canción/visita. No duplica la propina pagada (el pago está protegido por `TryBeginPayment()` en `:1867`/`:2172-2176` y `CalculateBonus()` tiene tope/capacidad en `MusicTasteTipPolicy`), ni duplica segundos (`AccumulateListeningSeconds` conserva/clampea). El efecto es ruido visual/reacción repetida y eventos `Changed` innecesarios.
- **Arreglo sugerido:** No limpiar la pista del dispositivo solo porque `RadioBusy` esté activo; conservar `key/track/sequence` y simplemente omitir lectura/lookup mientras la radio ocupa audio. Alternativa: si se quiere ocultar `Current` durante RadioBusy, no mutar `key/sequence` ni emitir `Changed` por esa transición.

### 2) [Media] PowerShell sí se lanza en Windows Editor (Android no)
- **Archivo/líneas:** `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:44-45`, `:91-113`, `:142-147`; integración `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:142-144`; proceso en `Assets/_Projet/Scripts/Phone/WindowsNowPlayingSource.cs:19-63`.
- **Qué ocurre:** `Supported()` devuelve `true` para `RuntimePlatform.WindowsEditor` y `WindowsPlayer` (`:44-45`). `UnifiedMusicHub` instala el servicio en esas plataformas (`UnifiedMusicHub.cs:142-144`) y el servicio crea `WindowsNowPlayingSource` bajo `#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)`.
- **Impacto:** Cumple "no se lance PowerShell en Android" (Android queda fuera por plataforma/compilación). **No cumple** la lectura literal "no se lance PowerShell en ... el editor": en Editor de Windows sí se lanzará cada ~5 s cuando la detección esté activada. Esto coincide con el diseño descrito por Codex ("El Editor lee el original"), pero contradice el criterio pedido en la tarea.
- **Arreglo sugerido:** Si la regla deseada es "nunca en editor", cambiar `Supported()` para excluir `WindowsEditor` y/o añadir guarda `!Application.isEditor`. Si la intención era solo excluir Android/editor no-Windows, aclarar criterio: el código actual ya excluye Android y editores no Windows por `#if`.

### 3) [Baja] `BeginErrorReadLine()` sin handler para stderr en el proceso PowerShell
- **Archivo/línea:** `Assets/_Projet/Scripts/Phone/WindowsNowPlayingSource.cs:44-45`.
- **Qué ocurre:** Se hace `process.BeginErrorReadLine();` con `RedirectStandardError = true`, pero no se suscribe `ErrorDataReceived`. El stdout sí se consume con `ReadToEndAsync()`.
- **Impacto:** Riesgo defensivo bajo de bloqueo si PowerShell escribiera suficiente stderr para llenar el buffer (el script actual es corto y en error escribe fallback a stdout + exit 1). No observé acumulación de procesos: hay `SemaphoreSlim` (`:18,24,61`), timeout 4.5 s (`:46-48`), `Kill()+WaitForExit(500)` en `finally` (`:52-58`) y `using var process`.
- **Arreglo sugerido:** Suscribir `process.ErrorDataReceived += (_, __) => { };` antes de `BeginErrorReadLine()`, o leer stderr con `ReadToEndAsync()` igual que stdout.

### 4) [Baja] `LocalTrackMetadata.Parse` puede lanzar excepción no capturada con ruta/directorio nulo
- **Archivo/líneas:** `Assets/_Projet/Scripts/Phone/MusicProviders/LocalTrackMetadata.cs:15-39`, `:55-63`.
- **Qué ocurre:** `Apply()` captura `IOException` y `UnauthorizedAccessException` alrededor de la lectura (`:33-38`), pero luego llama a `Parse(bytes, path)` (`:35`) y asigna resultados. Dentro de `Parse()`, `Path.GetDirectoryName(path)` puede devolver `null` en casos límite y `Path.GetFileName(null)` lanza `ArgumentNullException` en runtimes .NET/Mono. También una ruta `null` provocaría fallas antes del `try`.
- **Impacto:** Poco probable con rutas normales de biblioteca local; podría romper el escaneo/importación de una pista con ruta inesperada en vez de degradar a metadatos por nombre.
- **Arreglo sugerido:** Endurecer con `string dir = Path.GetDirectoryName(path ?? string.Empty) ?? string.Empty;` y capturar `Exception` de parseo en `Apply()` (degradando a título por nombre de archivo / género desconocido).

## Comprobaciones sin hallazgo

- **Bloqueo de hilo principal / PowerShell:** la lectura se hace en `Task.Run` y la corrutina espera con `yield return null` (`WindowsNowPlayingSource.cs:22-62`, `DeviceNowPlayingService.cs:174-187`). No hay espera bloqueante en el hilo principal.
- **Acumulación de procesos PowerShell:** un solo sondeo activo por `SemaphoreSlim.Wait(0)`; timeout 4.5 s; kill en `finally`; poll cada 5 s. No vi ruta de acumulación obvia.
- **Trabajo pesado por frame:** `CustomerController.Update()` solo llama `TrackMusicEnjoyment()` y actualiza UI de paciencia (`CustomerController.cs:359-363`); `UnifiedMusicHub.Update()` está limitado por temporizador de 6 s y condiciones de visibilidad/búsqueda (`UnifiedMusicHub.cs:164-174`); `DeviceNowPlayingService` usa corrutina con `WaitForSecondsRealtime(5f)`.
- **Peticiones web con opciones apagadas (detección dispositivo):** `Configure()` detiene lectura y guarda (`DeviceNowPlayingService.cs:138-147`); `BeginReading()` solo inicia con `Detect` activo (`:154-159`); `SearchUrl()` devuelve `null` si `!detect || !lookup || genres.ContainsKey(...)` (`:30-35`). No hay retry loop de red mientras la clave no cambia.
- **Persistencia / R29:** preferencias de dispositivo se guardan en `Application.persistentDataPath/RadioElqui/musica_dispositivo.json` (`DeviceNowPlayingService.cs:98-136`), no en `SaveData`. `UnifiedMusicHub` mantiene `RadioElqui/musica_usuario.json` (`UnifiedMusicHub.cs:120`).
- **Bono paciencia/propina sin tope o doble aplicación:** paciencia usa multiplicador `0.95` solo mientras `enjoyingMusic` (`CustomerController.cs:2164-2166`), no acumulativo. Propina musical se calcula una vez en flujo de pago protegido por `TryBeginPayment()` (`:1867`, `:1945-1958`, `:2172-2176`) y `MusicTasteTipPolicy.CalculateBonus()` aplica techo `MaximumBonusClp = 1500`, mínimo de satisfacción y 8 s (`MusicTasteTipPolicy.cs:25-29`, `:314-320`).
- **Parser ID3 con archivos corruptos:** límites de tamaño (256 KiB), validación de synchsafe, comprobación de tamaño de frame/ext header contra `end`, y salida en tamaños inválidos (`LocalTrackMetadata.cs:20-31`, `:85-122`). No vi lectura fuera de rango obvia en rutas normales/malformadas cubiertas por estas guardas. Ogg Vorbis también valida límites de página/segmento/campo (`:150-192`).
- **Android/editor no Windows:** el servicio fuente está detrás de `#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)` y doble guarda por `Supported()`. Android no aplica.
- **Errores en consola repetidos por ciclo:** `Warn()` de dispositivo está deduplicado en Editor (`DeviceNowPlayingService.cs:114-123`) y es no-op en player; el poll no emite `Changed` cuando la clave no cambia.

## No verificado (requiere Unity/ejecución real)
- Reproducción real de audio, transición de estado de Radio Elqui y percepción visual de la reacción repetida (hallazgo 1).
- Comportamiento real de WinRT/PowerShell con sesión GSMTC activa (el reporte de Codex ya indicó acceso denegado en su entorno).
- Costo real de `ScanTracks()` con bibliotecas locales muy grandes (escaneo síncrono al reescanear/buscar local; no por frame).

## Resumen
- Hallazgos reales a corregir/revisar: **1 media, 1 media (criterio/editor), 2 bajas**.
- No encontré evidencia de: fugas de procesos PowerShell, bloqueo de main thread, peticiones web de lookup con opciones apagadas, persistencia fuera de `RadioElqui/`, doble cobro de propina musical, ni lectura ID3 fuera de arreglo en los casos acotados por las guardas actuales.
