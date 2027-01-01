# PRIVACIDAD 286 - Villa del Chef (borrador de apoyo para Google Play)

**Alcance de esta revisión (solo lectura):** `Assets/_Projet/Documentation/POLITICA_PRIVACIDAD_BORRADOR.md` (encontrado en `Reports/L4_12/POLITICA_PRIVACIDAD_BORRADOR.md`), `Assets/_Projet/Documentation/LEGAL_MANIFEST_AND_ATTRIBUTIONS.md`, manifiestos Android dentro de `Assets/Plugins/Android` y búsquedas en `Assets/_Projet/Scripts` (red, permisos, micrófono, ubicación, identificadores, errores, ranking/cuentas, radio/detección de música).

**Aviso importante:** este informe resume lo visto en código. No es asesoría legal. No se ejecutó consola ni se compiló Android; no se confirmó el manifiesto final fusionado por Unity/Gradle.

## 1) Tabla: dato/permiso, archivo y línea, a dónde va, activación, y si existe en la primera versión

| Dato / permiso / comportamiento | Archivo y línea (evidencia) | A dónde va | ¿Se activa solo o lo activa el jugador? | ¿Existe en la primera versión? (solo restaurante; ciudad, multijugador, ranking y casino bloqueados) |
|---|---|---|---|---|
| Identificador aleatorio de instalación (`device_id` invitado) guardado en `PlayerPrefs` (`backend_device_id`, GUID) | `Assets/_Projet/Scripts/Network/Transport/BackendConfig.cs:13,34-47` | Se guarda localmente en el dispositivo; se envía al backend solo cuando se usa una función online que pide pase (`/api/v1/auth/guest`) | Se genera/lee cuando una función online lo necesita; no se pide nombre/correo | El código existe. La primera versión bloquea multijugador/ranking/funciones online de ciudad; no confirmé un uso activo en modo solo restaurante. |
| URL base de backend configurable (argumento `-servidor`, PlayerPrefs, `Resources/Backend/servidor.txt`; en editor/debug fallback `http://127.0.0.1:8000`) | `Assets/_Projet/Scripts/Network/Transport/BackendConfig.cs:15-31,63-70` | Define destino HTTP/WS si hay funciones online habilitadas | Automático según configuración/build; no hay pantalla de login en este código | Código existe. En primera versión sin multijugador/ranking online no debería usarse, pero la configuración existe en código. |
| Pase de invitado para online (POST JSON con `device_id`) | `Assets/_Projet/Scripts/Network/Transport/OnlineRelayTransport.cs:147-163`; usa `BackendConfig.IdEquipo` y `UnityWebRequest` a `{url}/api/v1/auth/guest` | Se envía al servidor backend configurado | Lo activa el jugador al usar juego online/matchmaking (crear/unirse sala) | No debería estar activo en primera versión (multijugador bloqueado). Código presente. |
| Partida online por WebSocket (código de sala, nombre visible, modo, paquetes de juego, resultado) | `Assets/_Projet/Scripts/Network/Transport/OnlineRelayTransport.cs:63-96,106-145,168-248` (`/ws/match/?token=...`, envía `name`, `mode`, `code`, `pkt`, `result`) | Servidor backend configurado (relay/match) | Lo activa el jugador al crear/unirse a sala online | No debería estar activo en primera versión (multijugador bloqueado). Código presente. |
| Ranking/registro de resultado de partida online (ganadas/perdidas/empatadas enviadas por servidor; cliente envía resultado) | `Assets/_Projet/Scripts/Network/Transport/OnlineRelayTransport.cs:50-94,240-242` | Servidor backend configurado | Lo activa flujo de partida online | No debería estar activo en primera versión (multijugador/ranking bloqueado). Código presente. |
| Cliente social/cuentas/amigos/mensajes/llamadas (HTTP + WebSocket) | `Assets/_Projet/Scripts/Social/SocialClient.cs:30-46,166-170,211-216,834-1077,1145-1191` (`/api/v1/social/*`, `/api/v1/account`, `/ws/social/?token=...`; perfil, código amigo, mensajes, reportes, borrado de cuenta) | Servidor backend configurado | Conexión/acciones iniciadas por uso de funciones sociales online; `Conectar()` se llama desde código cuando se usa esa capa | No debería estar activo en primera versión (funciones online/cuentas sociales no corresponden al modo solo restaurante). Código presente. |
| Audio de voz en llamada social (micrófono, PCM/mu-law) | `Assets/_Projet/Scripts/Social/LlamadaVoz.cs:11-88,174-206,292-365,459-543` usa `UnityEngine.Microphone.Start/GetPosition/End` y envía tramas por `SocialClient.EnviarAudio` | Audio capturado se envía al servidor social (relay WS) durante llamada activa | Lo activa el jugador al iniciar/contestar llamada; en Android solo si compila con `VILLA_LLAMADAS` (`LlamadaVoz.cs:206-216,238-242,462-526`) | No debería estar activo en primera versión (social/multijugador bloqueado). Código presente; captura en Android deshabilitada por compilación salvo define. |
| Estadísticas de actividad/progreso enviadas a backend (`/api/v1/stats`) | `Assets/_Projet/Scripts/Social/EstadisticasClient.cs:16-43,55-67,121-128,152-274` (play_seconds, dinero ganado/gastado/actual, nivel, XP, día, clientes/platos, victorias/derrotas VS CPU, character_id, versión, plataforma, session_id GUID) | Servidor backend configurado | Automático cada 60 s si: compartir actividad habilitado (default `PlayerPrefs` = 1), hay URL base y ya existe pase/perfil guardado; también intenta al reanudar/fin de VS. No crea pase por sí mismo (`TienePaseOPerfilGuardado`) | No debería estar activo en primera versión (ranking/online bloqueado). Riesgo de activación automática en builds con servidor configurado y pase previo; no confirmado en build final. |
| Detección de música del equipo (Windows: sesión multimedia global; Android: sesión activa vía NotificationListener) | `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:61-75,110-141,195-283`; `Assets/_Projet/Scripts/Phone/WindowsNowPlayingSource.cs:10-20`; `Assets/_Projet/Scripts/Phone/DeviceNowPlaying.ps1:1-35`; `Assets/_Projet/Scripts/Phone/AndroidNowPlayingSource.cs:8-58`; `Assets/_Projet/Plugins/Android/RadioElquiMedia.androidlib/src/main/java/cl/villadelchef/radio/RadioListener.java:17-67` | Lectura local del estado multimedia del dispositivo (título/artista/reproducción). No se envía por sí sola, salvo consulta de género opcional abajo | Lo activa el jugador al encender "Detectar música del equipo" (y en Android dar permiso de acceso a notificaciones) | Función de Radio Elqui en teléfono; puede existir en primera versión si la app de teléfono/Radio está disponible. No requiere servidor propio. |
| Permiso/servicio Android: acceso a notificaciones de medios (`BIND_NOTIFICATION_LISTENER_SERVICE`) | `Assets/_Projet/Plugins/Android/RadioElquiMedia.androidlib/AndroidManifest.xml:1-11`; `RadioListener.java:17-59` | Permite leer sesión multimedia activa (título/artista/estado playing) localmente | El jugador debe habilitar el acceso en ajustes de Android; el servicio se declara en manifiesto del plugin | Presente en código/plugin. Visible para Android si se incluye el plugin en el build. |
| Consulta opcional de género musical (iTunes Search) | `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:37-59,274-343` (envía título+artista a `https://itunes.apple.com/search?...entity=song&limit=1`) | API externa de Apple/iTunes | Solo si jugador activa "Detectar música del equipo" y "Buscar género en internet" (`detect`/`lookup` por defecto `false`, `DeviceNowPlayingService.cs:16-27`) | Puede existir en primera versión si Radio Elqui y detección están disponibles. Desactivado por defecto. |
| Búsqueda/reproducción de música online (Audius, ccMixter, Openverse) | `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:774-841` (Audius search/stream); `Assets/_Projet/Scripts/Phone/MusicProviders/AudiusProvider.cs:53-124`; `CcMixterProvider.cs:44-96`; `OpenverseProvider.cs:42-95`; validación/licencias en `RadioElquiFederatedProviders.cs:163-266` | APIs externas: `api.audius.co`, `ccmixter.org`, `api.openverse.org` y URLs de stream/audio devueltas por esas fuentes | Lo activa el jugador al buscar/reproducir en Radio Elqui | Puede existir en primera versión (Radio Elqui). Requiere internet para esas funciones. |
| Importación de audio local por selector de archivos (Android) | `Assets/_Projet/Plugins/Android/RadioElquiFilePicker.java:21-106` usa `ACTION_OPEN_DOCUMENT` (`audio/*`), copia a carpeta privada `RadioLocal` | Local al dispositivo (carpeta externa privada de la app) | Lo activa el jugador al importar audio | Puede existir en primera versión si Radio Elqui está disponible. |
| Caché temporal de stream de radio | `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:287,480,500-548` (según borrador de privacidad; en código visible: usa `temporaryCachePath` para reproducción) | Local temporal en dispositivo | Al reproducir stream online elegido por jugador | Puede existir en primera versión. |
| Apertura de enlace/app externa (Spotify/URLs) | `Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs:60-85` (`Application.OpenURL("spotify:")` / `https://open.spotify.com/`); `PhoneUIController.MusicUnified.cs:687` abre URL permitida | App/navegador externo | Lo activa el jugador al tocar acceso externo | Puede existir en primera versión si el acceso está visible; no lee credenciales de Spotify. |
| Guardado local de partida y preferencias | `Assets/_Projet/Scripts/Save/SaveManager.cs` (ruta `villadelchef_save.json` según borrador/línea citada en borrador), `PlayerPrefs` en varios sistemas (audio, tutorial, UI) | Local en dispositivo (`persistentDataPath` / PlayerPrefs) | Automático por juego / acciones del jugador | Sí, núcleo de primera versión (restaurante). |
| Álbum/postales: captura y carga local de imágenes | `Assets/_Projet/Scripts/Narrative/AlbumService.cs:421-441` guarda PNG en `persistentDataPath/AlbumPostals`; `Assets/_Projet/Scripts/UI/AlbumUI.cs:406-447` carga con `UnityWebRequestTexture.GetTexture("file://...")` | Local en dispositivo | Lo activa el jugador al capturar/ver postal | Depende de si álbum está habilitado en primera versión; el código no usa internet. |
| LAN P2P (TCP/UDP descubrimiento) para multijugador local | `Assets/_Projet/Scripts/Network/Transport/P2PNetworkServer.cs:43-68` (escucha TCP), `P2PNetworkClient.cs:32-113` (conecta TCP), `LanDiscoveryBeacon.cs:98-156,229-256` (UDP broadcast puerto 7779) | Red local (LAN/Wi-Fi local), no servidor de internet | Lo activa el jugador al usar modo LAN/multijugador | No debería estar activo en primera versión (multijugador bloqueado). Código presente. |
| Logs/errores locales (sin SDK de crash externo visto) | Búsquedas: `Debug.LogException`/`Debug.LogWarning` en varios scripts (ej. `SaveManager.cs:122,150`, `EconomyManager.cs:122,150`, QA/editor). No se halló `FirebaseAnalytics/Crashlytics/Sentry/Unity Analytics` en Scripts; test legal bloquea algunos SDKs (`Core/Editor/LegalManifestAndAttributionEditModeTests.cs:52-63`) | Consola/log local de Unity/dispositivo | Automático ante errores | Presente en código. No evidencia de envío externo de crashes. |
| Ubicación, cámara, contactos, anuncios, compras, identificador de publicidad | Búsquedas sin hallazgos de uso: `LocationService`, `Input.location`, `SystemInfo.deviceUniqueIdentifier`, `AdMob/UnityAds`, compras activas en scripts (el borrador menciona dependencia en manifest de paquetes sin uso en C#) | N/A | N/A | No hallado en scripts revisados. |

## 2) Borrador de respuestas para el formulario "Seguridad de los datos" de Google Play (solo con lo leído)

> Base usada: código/manifiestos revisados + borrador de privacidad existente. Verificar antes de publicar porque la configuración final de build/Unity puede cambiar permisos o endpoints.

- **¿La app recopila o comparte datos de usuario?**
  - **Datos propios del desarrollador (servidor propio):** por código actual, la app puede enviar datos a un backend configurable solo en funciones online (pase invitado con `device_id` aleatorio, nombre/modo/código de sala, resultados de partida, datos sociales/cuenta, y estadísticas si se cumplen condiciones). Estas funciones corresponden a multijugador/social/ranking y deberían estar bloqueadas en la primera versión "solo restaurante".
  - **Datos enviados a terceros por funciones de radio/detección musical:** si el jugador usa Radio Elqui online o activa búsqueda de género, se hacen solicitudes HTTPS a Audius/ccMixter/Openverse y opcionalmente a iTunes Search (título/artista). Esto lo inicia el jugador (o la opción manual de detección+lookup).
- **¿Los datos se cifran en tránsito?** 
  - Las URLs vistas usan HTTPS/WSS para APIs externas y para backend cuando la URL base es https (`BackendConfig.UrlPartidas` y clientes usan HTTPS/WSS según base; también acepta http/ws si se configura así). No se debe declarar cifrado universal sin confirmar la URL real de producción.
- **¿El usuario puede solicitar eliminación de datos?**
  - Locales: sí, borrando datos de app/desinstalando (guardado local y archivos en `persistentDataPath`).
  - Cuenta social/backend: existe endpoint de borrado `DELETE /api/v1/account` en `SocialClient` (solo si se usa backend/cuenta). Confirmar proceso real de backend antes de declararlo en Play Console.
- **Tipos de datos que podrían aplicar (según funciones habilitadas):**
  - **Identificadores del dispositivo u otros IDs:** ID aleatorio de instalación generado por la app (`backend_device_id`) para pase invitado/online. No se halló GAID/IDFA/deviceUniqueIdentifier.
  - **Información personal:** nombre de jugador/apodo en funciones sociales/VS online (`name`) cuando el usuario participa.
  - **Actividad en apps / actividad del juego:** estadísticas de progreso enviadas a `/api/v1/stats` (tiempo jugado, dinero/XP/nivel/día, clientes/platos, resultados VS CPU) y resultados de partidas online.
  - **Mensajes / contenido de usuario:** mensajes sociales y reportes si se usan funciones sociales.
  - **Audio:** voz de micrófono durante llamadas sociales (si se usa esa función y plataforma/define lo permite).
  - **Archivos de audio y música:** pistas locales seleccionadas por el usuario para Radio Elqui; metadatos de sesión multimedia (título/artista/estado) si se activa detección.
  - **Búsqueda en app:** consultas de búsqueda de música enviadas a proveedores de Radio Elqui.
- **¿Se comparten datos con terceros?**
  - Con proveedores de música/APIs (Audius, ccMixter, Openverse, iTunes Search) se envían consultas necesarias para la función; también reciben metadatos técnicos normales de conexión (p. ej. IP) por ser solicitudes de red. No vi SDK publicitario.
  - Con backend propio: solo si se usan funciones online/social/estadísticas y hay servidor configurado.
- **¿Para qué fines?** funcionalidad de la app (radio/música), funciones sociales/multijugador online, y estadísticas de progreso (si se habilitan).
- **¿La recolección es opcional?** Radio online/detección/género: iniciada por usuario u opción apagada por defecto. Online/social: por uso de esas funciones. Estadísticas: controlada por preferencia `VDC_ShareActivity` (default en código: activada) pero además requiere servidor y pase/perfil previo.

## 3) Contenido que puede subir la edad del juego

| Contenido | Evidencia en código | ¿Está en la primera versión? |
|---|---|---|
| **Apuestas ficticias / casino (dinero del juego)** | Módulo `Assets/_Projet/Scripts/Casino/*` (ej. `TragamonedasLogica.cs:8-19,146-169`, `PichangaLogica.cs:8-17,182-239`, `CasinoLimites.cs:10-27,143`); UI de casino (`UI/Casino/*`). Apuestas VS entre jugadores con dinero del juego: `UI/Multiplayer/ApuestaUI.cs` y lógica VS en `Network/Modes/ChefVsChefController.cs` (AGENTS también lo documenta). | Según alcance indicado por ti: **casino bloqueado** y **multijugador bloqueado** en primera versión. El código existe en el proyecto. |
| **Peleas / violencia caricaturesca de combate** | Modo VS incluye pelea de desempate/solo pelea (`ChefVsChefController.cs:26-28,50-153,316-337`, modos `SoloPelea`/`Completo`); frases de resultado en `UI/Multiplayer/FrasesVs.cs`. No vi sangre/gore en esta revisión. | **Multijugador/VS bloqueado** en primera versión; además VS está bloqueado por defecto (`IsVsModeUnlocked => QaPlaytestUnlockEnabled`, `ChefVsChefController.cs:45-52,126-131`). |
| **Alcohol** | Referencia a receta `rec_pisco_sour_elqui` en código (`Scripts/Restaurant/RestaurantIdentityEvaluator.cs:239`, tests/editor de recetas). Es una referencia temática de receta dentro del juego. | La receta/nombre puede existir en datos del juego; no confirmé si está disponible en primera versión "solo restaurante". No hay compra/consumo real de alcohol. |
| **Lenguaje** | `UI/Multiplayer/FrasesVs.cs` contiene frases coloquiales chilenas (humor, jerga, algunas expresiones fuertes suaves como "penca la wea" en contexto de personaje). El archivo indica que son frases de personajes y "no corregirlas"; no se observó un filtro de palabrotas. | Ligado a VS/multijugador en gran parte. Riesgo bajo-moderado de lenguaje coloquial si se muestra en primera versión. |

## 4) Diferencias entre el borrador de privacidad y lo que el código hace de verdad

1. **El borrador dice "sin cuentas de usuario" y "sin servidor / sin inicio de sesión ni sincronización en la nube activa".** 
   - Código real: existen clientes de backend para pase invitado, partidas online, social/cuenta, mensajes, reportes, borrado de cuenta y estadísticas (`BackendConfig.cs`, `OnlineRelayTransport.cs`, `SocialClient.cs`, `EstadisticasClient.cs`). Esto contradice el borrador si esas funciones se habilitan/publican.
2. **El borrador no menciona micrófono/voz.** 
   - Código real: `LlamadaVoz.cs` captura micrófono con `UnityEngine.Microphone` para llamadas sociales y envía audio por WebSocket. En Android la captura está condicionada por `#if !UNITY_ANDROID || VILLA_LLAMADAS`, pero igual debe revisarse para la build real.
3. **El borrador no menciona estadísticas de juego enviadas a servidor.** 
   - Código real: `EstadisticasClient.cs` puede enviar métricas de progreso a `/api/v1/stats` cada 60 s cuando hay compartir actividad habilitado y ya existe pase/perfil; además incluye `session_id` GUID y `platform/client_version`.
4. **El borrador no menciona el ID aleatorio de instalación (`backend_device_id`).** 
   - Código real: `BackendConfig.IdEquipo` genera y guarda un GUID en PlayerPrefs y lo usa como `device_id` para pase invitado.
5. **Radio Elqui: en general coincide, con matices.** 
   - Coincide: detección opcional, lookup iTunes desactivado por defecto, permisos/notificación listener para sesiones multimedia en Android, importación local por selector, almacenamiento local, uso de Audius/ccMixter/Openverse.
   - Matiz: `RadioListener.java` no solicita permiso de micrófono ni almacenamiento amplio; solo lee metadata de sesión de medios. El manifiesto del plugin declara `BIND_NOTIFICATION_LISTENER_SERVICE`.
6. **"Sin telemetría/SDKs de tracking" (borrador/legal).** 
   - Parcialmente consistente en código revisado: no vi Firebase Analytics/Crashlytics/AdMob/AppsFlyer en scripts. Pero sí hay telemetría propia potencial (`EstadisticasClient`) y clientes HTTP/WS propios. Además hay logs locales con `Debug.Log*`.
7. **Manifest/permisos Android.** 
   - Hallado en plugins: solo `BIND_NOTIFICATION_LISTENER_SERVICE` (RadioElquiMedia). No vi `RECORD_AUDIO`, `INTERNET`, `LOCATION`, `CAMERA` en manifiestos de `Assets/Plugins`. No pude confirmar el manifiesto final fusionado de Unity (y el borrador dice `ForceInternetPermission: 0` en ProjectSettings, no verificado en esta lectura).

## 5) Lo que no pude confirmar (dudas)

- **Manifest final de Android** (fusionado por Unity/Gradle): no verifiqué `ProjectSettings/ProjectSettings.asset` ni el build generado; por eso no puedo afirmar con 100% certeza los permisos finales (`INTERNET`, micrófono, etc.).
- **Si Radio Elqui / social / VS / casino están realmente accesibles en la "primera versión"**. El código existe; el alcance indicado dice que ciudad, multijugador, ranking y casino están bloqueados. Vi bloqueo por defecto de VS (`IsVsModeUnlocked` depende de QA/unlock de prueba), pero no revisé todas las escenas/menús para confirmar que no haya rutas de acceso.
- **Si el backend está configurado en producción** (`Resources/Backend/servidor.txt`, PlayerPrefs o argumento). `BackendConfig` puede apuntar a localhost en editor/debug si no hay URL.
- **Si se usa micrófono en builds Android reales**: depende de define `VILLA_LLAMADAS` y de la inclusión de la UI de llamada.
- **Política/contratos de terceros** (Audius, ccMixter, Openverse, Apple/iTunes, backend propio): no se revisaron términos externos; solo endpoints usados por código.
- **Contenido de edad completo**: revisé indicadores (casino/apuestas/pelea/alcohol/lenguaje) por búsqueda de código, pero no hice auditoría exhaustiva de todos los textos/diálogos/assets narrativos.
- **Existencia de claves/secretos**: no vi claves API en los archivos leídos; no hice una búsqueda de secretos exhaustiva. Si aparece alguna, no debe copiarse en reportes públicos. 

## Evidencia puntual (resumen rápido)

- Privacidad borrador: `Reports/L4_12/POLITICA_PRIVACIDAD_BORRADOR.md`.
- Manifiesto legal: `Assets/_Projet/Documentation/LEGAL_MANIFEST_AND_ATTRIBUTIONS.md`.
- Manifest plugin Android: `Assets/_Projet/Plugins/Android/RadioElquiMedia.androidlib/AndroidManifest.xml`.
- Servicio notificaciones/media Android: `Assets/_Projet/Plugins/Android/RadioElquiMedia.androidlib/src/main/java/cl/villadelchef/radio/RadioListener.java`.
- Config backend/ID instalación: `Assets/_Projet/Scripts/Network/Transport/BackendConfig.cs`.
- Online relay: `Assets/_Projet/Scripts/Network/Transport/OnlineRelayTransport.cs`.
- Social/cuenta/mensajes/llamadas: `Assets/_Projet/Scripts/Social/SocialClient.cs`, `Assets/_Projet/Scripts/Social/LlamadaVoz.cs`.
- Estadísticas: `Assets/_Projet/Scripts/Social/EstadisticasClient.cs`.
- Radio/detección música: `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs`, `WindowsNowPlayingSource.cs`, `DeviceNowPlaying.ps1`, `AndroidNowPlayingSource.cs`, `UnifiedMusicHub.cs`, `RadioElquiFederatedProviders.cs`, proveedores `MusicProviders/*.cs`.
- Importación audio local Android: `Assets/_Projet/Plugins/Android/RadioElquiFilePicker.java`.
- Casino/apuestas/VS: `Assets/_Projet/Scripts/Casino/*`, `Assets/_Projet/Scripts/UI/Casino/*`, `Assets/_Projet/Scripts/UI/Multiplayer/ApuestaUI.cs`, `Assets/_Projet/Scripts/Network/Modes/ChefVsChefController.cs`, `Assets/_Projet/Scripts/UI/Multiplayer/FrasesVs.cs`.

## 6) Actualización 299: registro de errores

Desde este encargo el juego compilado sí envía informes de fallas (reemplaza lo dicho antes sobre "logs/errores solo locales").

| Qué | Detalle |
|---|---|
| Qué se recoge | Mensaje y pila del error; las 30 líneas de registro anteriores; escena; versión; plataforma; modelo y sistema del equipo; RAM y memoria usada; resolución; minutos de sesión; día y nivel del juego; fecha; un id al azar propio de los informes (`VDC_ErrorReportsId`). Si hay sesión en línea, el informe queda ligado a esa cuenta. El servidor, como en todo pedido, ve la dirección IP (no se guarda con el informe). |
| Qué se borra antes de guardar | Nombre de usuario en rutas, correos, pases y claves, direcciones de servidores e IP, nombres de amigos, el propio y los últimos mensajes de chat conocidos. |
| Para qué | Encontrar y reparar fallas. No se usa para publicidad ni se comparte. |
| Cuánto dura | En el equipo: hasta enviarse (máximo 50 informes y 1 MB). En el servidor: las apariciones se borran a los 90 días; el grupo de error (mensaje, pila, contadores, hash del id) se conserva. |
| Cómo apagarlo | "Enviar informes de errores" en Ajustes del teléfono o en Opciones del menú. Viene encendido. Al apagarlo se borra lo pendiente. |
| Google Play, "Seguridad de los datos" | Rendimiento y diagnóstico de la app: declarar **Registros de fallas** y **Diagnósticos**; recopilados, no compartidos, opcionales (se pueden apagar), para funcionamiento de la app. Por el id al azar, declarar también "ID de dispositivo u otros ID". |

La política de privacidad publicada tiene que mencionar esto antes de subir a Play.
