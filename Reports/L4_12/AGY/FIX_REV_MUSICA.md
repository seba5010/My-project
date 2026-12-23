# FIX_REV_MUSICA

DeviceNowPlayingService conserva la identidad y secuencia del equipo durante Radio Elqui. Si el sondeo encuentra la radio ocupada, oculta la pista hasta refrescarla y evita emitir un cambio ficticio de canción.

CustomerController aplica MusicVisitReactions en el punto común de reacción del seguimiento y la máquina de música. Cada visita registra título y artista sin distinguir mayúsculas ni espacios externos, además de los géneros favoritos normalizados. Una coincidencia por canción o género impide repetir el mensaje. El historial se limpia al reiniciar la visita y vive en memoria. No se guarda al cerrar el juego.

Se conservan los 8 s máximos de escucha acumulada por visita, el multiplicador de paciencia sin acumulación y el cálculo único de propina protegido por TryBeginPayment. Cambiar de fuente no crea otro bono.

En Windows Editor se mantiene PowerShell con detección activada. BeginReading y el bucle de sondeo comprueban Detect. La fuente vuelve a comprobar cancelación antes de iniciar el proceso y consume stderr de manera asíncrona con un manejador explícito. LocalTrackMetadata admite rutas nulas y directorios ausentes.

MusicaAfinidadEditModeTests incorpora casos de canción repetida con otras etiquetas, género repetido, alias, nueva visita y ruta nula. precompila.py dio 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. Sin ejecutar Unity, las pruebas EditMode ni la detección real del equipo.
