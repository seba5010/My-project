# Radio Elqui V3 — Auditoría e implementación

Fecha de corte: 2026-10-26  
Motor verificado: Unity 6000.6.2f1  
Alcance: aplicación Radio Elqui del teléfono; no se modificaron escenas, arte, economía ni NPC.

## Resumen ejecutivo

Radio Elqui V2 ya tenía un único reproductor (`CustomRadioManager`), cola, historial, repetición, playlists, importación TXT/CSV y persistencia en `Application.persistentDataPath/RadioElqui/musica_usuario.json`. Esas piezas se conservaron.

V3 separa búsqueda y política de reproducción mediante proveedores. Audius continúa activo; la biblioteca personal es un proveedor local reproducible sin conexión; Audiomack queda implementado como punto de extensión **desactivado** porque no se verificaron credenciales ni una licencia comercial que autorice reproducir su catálogo dentro del videojuego.

## Diagnóstico inicial

| Área | Estado inicial | Diagnóstico |
|---|---|---|
| Reproductor | APROBADO | Un `AudioSource` dedicado; pausa el BGM sin detener efectos de cocina. |
| Cola/historial/playlists | APROBADO | Implementados en `UnifiedMusicHub`; no era necesario duplicarlos. |
| Persistencia | APROBADO CON MEJORA | Ruta canónica correcta; se elevó el modelo a versión 3 y se preservan registros V2. |
| Búsqueda | FALLIDO | Acoplada directamente a Audius; sin contrato común de proveedores. |
| Relevancia | APROBADO CON MEJORA | Ya rechazaba falsos positivos importantes; se extrajo a un matcher reutilizable. |
| Catálogo no reproducible | FALLIDO | El modelo no expresaba formalmente disponibilidad/derechos. |
| Archivos locales Windows | BLOQUEADO | Requería copiar archivos manualmente a `RadioLocal`. |
| Archivos locales Android | BLOQUEADO | No había selector SAF; `content://` no estaba soportado. |
| UI móvil | APROBADO CON MEJORA | Ya tenía Safe Area, tamaños físicos mínimos y scroll; faltaban fuente/estado claros y selector local. |
| Audio cancelado | APROBADO CON MEJORA | Se abortaba la solicitud; faltaba una generación explícita para blindar respuestas antiguas. |

## Arquitectura V3

`UnifiedMusicHub` sigue siendo el único propietario de cola, historial, playlists y archivo persistente. `CustomRadioManager` sigue siendo el único reproductor. La búsqueda se distribuye así:

```text
Radio Elqui UI
    -> UnifiedMusicHub
        -> MusicSearchCoordinator
            -> AudiusProvider (activo, streaming autorizado por la API)
            -> LocalMusicProvider (activo, archivos personales)
            -> AudiomackProvider (desactivado)
        -> MusicTrackMatcher (relevancia y deduplicación)
        -> MusicRightsPolicy (DISPONIBLE / NO DISPONIBLE / ARCHIVO LOCAL)
        -> CustomRadioManager (un solo AudioSource)
```

Las búsquedas habilitadas se ejecutan concurrentemente como coroutines, comparten cancelación, deduplican por título/artista normalizados y ordenan exactas antes que parciales. Una consulta anterior no puede sustituir los resultados de una consulta nueva.

El modelo `VillaMusicTrack` añadió `sourceLabel` y `availability`. La migración infiere esos campos para pistas V2 sin eliminar IDs, orden, playlists o historial. Una pista sin audio autorizado se conserva, pero no muestra una acción Play funcional.

## Proveedores investigados

### Audius — APROBADO

- Documentación oficial: https://docs.audius.org/developers/introduction/overview/
- La API oficial declara búsqueda y streaming de pistas.
- El endpoint público respondió el 2026-10-26 y el endpoint `/stream` redirigió correctamente a un nodo creador, terminando en `HTTP 200` con `Content-Type: audio/mpeg`.
- V3 controla HTTP 429/5xx, hace un reintento breve, cancela solicitudes antiguas, sigue redirecciones de Unity y sólo marca como reproducibles las pistas `is_streamable`.
- La reproducción audible completa no se puede aprobar sólo con HTTP; requiere una sesión con salida de audio real.

### Audiomack — BLOQUEADO / DESACTIVADO

- Documentación oficial: https://audiomack.com/data-api/docs
- Términos oficiales: https://audiomack.com/about/terms-of-service
- La documentación pública describe búsqueda y `POST /v1/music/:id/play`, pero usa OAuth 1.0a con consumer key/secret.
- No se encontró una concesión pública inequívoca para incrustar reproducción comercial del catálogo en un videojuego.
- No se incorporaron secretos, scraping, endpoints privados ni reproducción. Para habilitarlo hacen falta credenciales emitidas para Villa del Chef, revisión de licencia y pruebas con pistas autorizadas.

### Spotify y YouTube Music — NO IMPLEMENTADO POR DISEÑO

No se consultan ni descargan. El importador existente sólo lee metadatos TXT/CSV exportados por el usuario; las canciones quedan no reproducibles hasta encontrar una coincidencia exacta autorizada.

## Resultados reales de búsqueda Audius (2026-10-26)

| Consulta | Respuesta cruda | Resultado esperado tras filtro V3 |
|---|---:|---|
| `Kidd Voodoo` | 2 | 0; ambos eran de `VooDooGod1` y no se presentan como coincidencia exacta. |
| `Cris MJ` | 5 | Sólo coincidencias cuyo título o artista contiene realmente la consulta; se muestra el artista real. |
| `Young Cister` | 5 | Se conservan las coincidencias de título/artista y se descartan resultados ajenos. |
| `deadmau5` | 5 | Coincidencias exactas de artista primero; todas reportaron `is_streamable=true`. |
| `artista inexistente radio elqui zzz` | 0 | Mensaje claro sin inventar resultados. |

La tolerancia tipográfica sólo se aplica a nombres suficientemente largos y a distancia de edición máxima 2. No transforma un uploader distinto en coincidencia exacta.

## Música local

### Windows

`LocalMusicImportService` abre el selector nativo de Windows y acepta MP3, WAV u OGG. El archivo elegido se copia por streaming a `persistentDataPath/RadioLocal`; se limita a 512 MB y se deduplica mediante SHA-256 antes de crear una copia. No se recorre almacenamiento fuera de la selección del usuario.

### Android

`RadioElquiFilePicker.java` usa `ACTION_OPEN_DOCUMENT`, `CATEGORY_OPENABLE` y `audio/*`. Lee el `content://` con `ContentResolver`, copia por bloques al directorio privado de la aplicación, valida tamaño/formato, deduplica por SHA-256 y elimina el temporal al fallar. No solicita acceso masivo al almacenamiento.

El código Java compiló contra Android API 34 y `classes.jar` de Unity. Usa `android.app.Fragment` por compatibilidad directa con `UnityPlayerActivity`; esa API está deprecada, pero compila. Una futura migración a AndroidX debe hacerse sólo cuando el proyecto declare esa dependencia.

## Interfaz

- Conserva exactamente `Buscar | Cola | Playlists | Historial`.
- El buscador y el botón Buscar permanecen al inicio de la pantalla.
- Añade `Elegir archivo personal` y `Ver biblioteca local`.
- Cada tarjeta separa título, artista, fuente, género y disponibilidad.
- `NO DISPONIBLE` no crea botón Play.
- Las tarjetas y controles aumentan su altura según la escala física; los listados conservan `RectMask2D` y scroll interno.
- La UI general del teléfono ya aplica `Screen.safeArea`; el campo permite teclado móvil visible y la búsqueda está al principio del scroll para evitar quedar bajo el teclado.

## Archivos creados o modificados

- Modificados: `UnifiedMusicHub.cs`, `CustomRadioManager.cs`, `PhoneUIController.MusicUnified.cs`.
- Creados en `Scripts/Phone/MusicProviders/`: contratos, política de derechos, matcher, coordinador, proveedores Audius/Audiomack/local y servicio de importación.
- Creado: `Plugins/Android/RadioElquiFilePicker.java`.
- Creado: `Scripts/Core/Editor/RadioElquiV3Tests.cs`.
- No se modificaron `AudioManager.cs`, `RestaurantBootstrap.cs`, `PhoneUIController.cs`, `PlaylistImportParser.cs` ni colecciones persistentes del usuario.

## Matriz de pruebas

| Prueba | Estado | Evidencia / limitación |
|---|---|---|
| Compilación C# Unity | APROBADO | Unity batchmode 6000.6.2f1, salida 0; sólo 2 warnings preexistentes no relacionados. |
| Suite EditMode afectada (RadioElqui + PhoneMusic) | APROBADO | 21/21 pruebas, 0 fallos, corrida final posterior a los cambios de código. |
| Compilación Java SAF | APROBADO | `javac` salida 0 contra Android API 34 y Unity `classes.jar`; sólo avisos de API deprecada. |
| API Audius: búsqueda | APROBADO | Consultas reales listadas arriba, HTTP 200. |
| API Audius: redirección de stream | APROBADO | 302 a nodo creador y 200 `audio/mpeg`; valida transporte, no audibilidad. |
| Artista inexistente | APROBADO | 0 resultados reales. |
| Error tipográfico y falsos positivos | APROBADO | Pruebas NUnit existentes y V3. |
| Importación TXT/CSV | APROBADO | Incluida en la suite afectada de 21/21 pruebas EditMode. |
| Selección interactiva Windows | NO EJECUTADO | Requiere sesión gráfica y selección humana. |
| Selección SAF Android | NO EJECUTADO | El puente compila; requiere APK instalado y selección real desde proveedor de documentos. |
| Reproducción audible completa | NO EJECUTADO | Batchmode no acredita salida audible. |
| Pausa/reanudación y posición | NO EJECUTADO | Requiere Play Mode con un clip real. |
| Siguiente/anterior y cola | NO EJECUTADO | Lógica compilada; requiere Play Mode audible. |
| Cierre/reapertura del teléfono | NO EJECUTADO | El reproductor no depende de la vista; falta prueba manual. |
| Reinicio y migración de biblioteca real | NO EJECUTADO | Migración unitaria cubierta; falta copia real de un save V2. |
| Modo sin internet con archivo local | NO EJECUTADO | Arquitectura local no usa red; requiere prueba de dispositivo. |
| UI pequeña/mediana/grande | NO EJECUTADO | Requiere capturas Game View y dispositivo Android alargado. |
| APK Android real | NO EJECUTADO | No se afirma aprobación sin instalar y ejecutar el APK. |

## Dependencia futura de NPC

`OnGenreChanged` se conserva. Sólo se emite el género cuando `CustomRadioManager` confirma que el `AudioSource` comenzó a reproducir la pista actual; se limpia al detener/fallar. No se añadieron gustos, animaciones, recompensas ni bonificaciones económicas.

## Bloqueos para versión 1.0

1. Ejecutar un APK en al menos un Android compatible y validar SAF con `content://`, archivo grande, cancelación, duplicado y reproducción sin red.
2. Probar salida audible completa en Windows y Android: cambio de pista, pausa/posición, final natural, repetición y fallos de red.
3. Hacer QA visual de Radio Elqui en resoluciones pequeñas, medianas, grandes y relación alargada con teclado abierto.
4. Migrar una copia real de `musica_usuario.json` V2 y reiniciar el juego dos veces.
5. No habilitar Audiomack hasta obtener credenciales, autorización comercial escrita y pistas de prueba autorizadas.

VERDICT: la base V3 es compilable y segura frente a fuentes no autorizadas; la publicación 1.0 permanece **BLOQUEADA** hasta completar pruebas manuales de audio, UI y APK Android.
