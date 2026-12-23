# REV_RADIO_ANTIGRAVITY · 2026-12-23

Revisión estática según R29 y 2b. Contrasté QA_RADIO_SIN_INTERNET.md con git diff y los archivos actuales. DeviceNowPlayingService.cs figura sin seguimiento en Git, por lo que revisé su contenido completo sin atribuir cambios individuales.

## Correcciones

- DeviceNowPlayingService consultaba musica_dispositivo.json solo si faltaba el archivo principal. Ahora recupera las preferencias anteriores cuando falta la sección deviceMusic, aunque ya haya playlists. La sección nueva tiene prioridad incluso si ambas opciones están apagadas. La migración se guarda en la próxima escritura de preferencias o caché.
- Guardar preferencias tras un error de lectura podía sustituir la biblioteca por un objeto vacío. Ahora se cancela esa escritura. UnifiedMusicHub también cancela el guardado si falla la lectura del JSON existente. Si falló la carga inicial, bloquea la escritura de la biblioteca durante la vida de esa instancia para proteger los datos. Los cambios en memoria de esa sesión podrían perderse.
- La consulta de género dependía del cambio de pista. Ahora el sondeo vuelve a consultar la misma canción cuando CanQueryApi lo permite y falta en caché, sin cambiar PlaybackSequence. Una respuesta inválida de iTunes tampoco se guarda como éxito. Una lista de resultados vacía válida conserva la caché negativa. Se mantienen timeout de 4 s, límite de 5 s y espera progresiva.

## Revisión sin cambios

- Windows usa el lector multimedia y DeviceMusicBuildProcessor incluye DeviceNowPlaying.ps1. Android comprueba hasAccess antes de leer en RadioListener.java. Sin preferencias, detect y lookup siguen apagadas. La consulta externa requiere ambas.
- LocalMusicProvider escanea y crea metadatos sin iniciar otra fuente de audio. El anfitrión RadioElqui_Persistent usa DontDestroyOnLoad. Awake descarta duplicados antes de crear la fuente. Solo la instancia propietaria detiene y limpia su fuente en OnDestroy. AudioManager consulta MusicBlocked. No encontré una regresión clara de continuidad o superposición en esta ruta.

## Verificación

RevRadioAntigravityEditModeTests.cs cubre selección de plataforma, valores iniciales, espera y caché, respuestas inválidas, migración con listas existentes y rechazo de JSON truncado. Usa datos en memoria.

python Reports/Dispatch/precompila.py

    Assembly-CSharp: 0 errores (5 archivos nuevos)
    Assembly-CSharp-Editor: 0 errores (58 archivos nuevos)
    Jugador-PC: 0 errores (5 archivos nuevos)
    Jugador-Android: 0 errores (5 archivos nuevos)

No ejecuté Unity ni las pruebas EditMode. Quedan sin comprobar en ejecución la detección nativa, la recuperación real de red y la continuidad audible entre escenas.
