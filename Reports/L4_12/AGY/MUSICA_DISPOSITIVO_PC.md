# Música del dispositivo en PC · 23 de diciembre de 2026

## Diseño y privacidad

R29, punto 2b. Radio Elqui tiene prioridad mientras reproduce o carga. En Windows, al activar la detección se consulta la sesión actual y, si no reproduce, las demás sesiones hasta encontrar una que esté reproduciendo y publique un título. Solo se leen estado, título y artista. Una aplicación sin controles multimedia de Windows queda fuera de alcance. No se controla, captura ni descarga audio.

El servicio consulta cada cinco segundos aproximadamente en segundo plano. Usa Windows PowerShell 5.1 sin ventana ni perfil, con ExecutionPolicy Bypass limitado al proceso hijo para ejecutar el archivo local incluido. No cambia la política del sistema. El comando no incluye metadatos. Un semáforo impide sondeos simultáneos y el proceso se cancela al desactivar la detección o superar 4,5 segundos. Sin datos válidos se retira la pista. Se admite un único aviso en Editor.

Ambas opciones nacen apagadas. Solo con ambas activadas se envían título y artista a iTunes Search mediante HTTPS. Se usa primaryGenreName del primer resultado, que puede ser una coincidencia incorrecta. Una respuesta sin género queda almacenada como Desconocido. Si falla el transporte se puede reintentar cuando vuelva a cambiar la canción. Al apagar la búsqueda se ignora también la caché.

Las preferencias y el diccionario de géneros por huella SHA-256 de título y artista se escriben mediante archivo temporal y reemplazo en Application.persistentDataPath/RadioElqui/musica_dispositivo.json. No se guarda un historial en texto claro ni se modifica SaveData, la cola o las listas de la radio.

## Archivos bajo Assets/_Projet/Scripts

- Phone/DeviceNowPlaying.ps1 consulta WinRT y devuelve una línea JSON UTF-8.
- Phone/WindowsNowPlayingSource.cs define IDeviceNowPlayingSource y ejecuta el sondeo.
- Core/Editor/DeviceMusicBuildProcessor.cs incluye el script como StreamingAssets/DeviceNowPlaying.ps1 en builds Windows. El Editor lee el original.
- Phone/UnifiedMusicHub.cs instala Phone/DeviceNowPlayingService.cs en el mismo objeto. El servicio publica Current y Changed, gestiona las opciones y consulta el catálogo.
- UI/PhoneUIController.MusicUnified.cs agrega los dos interruptores y actualiza el texto sin reconstruir la pantalla al cambiar una pista.
- Economy/MusicTasteTipPolicy.cs y Customers/CustomerController.cs seleccionan una pista y secuencia comunes. Los identificadores negativos desde -2 distinguen el equipo de la radio. Con género compatible se reutilizan ReactToMusicTrack, los segundos de escucha, la paciencia y las propinas con sus topes existentes. La consulta de peatones también usa esta política. Sin género reconocido no hay bono.
- Core/Editor/MusicaDispositivoEditModeTests.cs cubre JSON, opciones, caché, ausencia de URL sin permisos y plataformas.

## Verificación realizada sin abrir Unity

- Roslyn con referencias locales del proyecto compiló código de juego, procesador de build y pruebas. El compilador de pruebas emitió CS1701 sobre netstandard 2.0 y 2.1 de Newtonsoft.Json ya instalado.
- 17 casos NUnit pasaron por invocación directa con .NET 10 fuera de Unity. Archivos de verificación en Temp/DeviceMusicPC.
- PowerShell 5.1 cargó WinRT, pero RequestAsync devolvió acceso denegado en el entorno de ejecución. Salida de contingencia exacta, código 1, sin datos personales.

~~~json
{"playing":false,"title":"","artist":""}
~~~

No se comprobó una sesión real, la consulta de red, el empaquetado ni la presentación en ejecución.

## Prueba manual pendiente en Windows

1. Ejecutar MusicaDispositivoEditModeTests en EditMode. Generar un jugador Windows Mono y comprobar que el directorio StreamingAssets de la build contiene DeviceNowPlaying.ps1.
2. Con preferencias nuevas abrir Teléfono → Radio Elqui. Verificar ambos interruptores apagados y ausencia de sondeos. Reproducir una canción en una aplicación que publique controles multimedia.
3. Activar solo Detectar música del equipo. Verificar Escuchando con título y artista, sin género, consulta web ni bono. Cambiar de canción, pausar y reanudar. Comprobar que no aparecen ventanas ni procesos simultáneos.
4. Activar Buscar género en internet. Confirmar una consulta por pista nueva, género normalizado y reacción única de un cliente sentado con preferencia compatible. Comprobar la paciencia y los topes al pagar. Volver a la pista y reiniciar para comprobar la caché y las opciones.
5. Iniciar Radio Elqui y comprobar su prioridad. Detenerla para recuperar la detección. Apagar la búsqueda y verificar que desaparece el género incluso con caché. Desactivar la detección y confirmar que cesan los sondeos.
6. Sin sesión, sin red o con acceso denegado verificar continuidad del juego y como máximo un aviso del servicio en Editor.

## Android

Pendiente implementar IDeviceNowPlayingSource con acceso a notificaciones multimedia autorizado explícitamente por el jugador, manejar denegación y revocación y habilitar la plataforma en el instalador y el servicio. Mantener los mismos límites de lectura y consentimiento independiente para internet.
