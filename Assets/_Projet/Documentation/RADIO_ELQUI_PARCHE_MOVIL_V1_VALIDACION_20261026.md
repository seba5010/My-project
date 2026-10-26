# Radio Elqui — integración y validación del parche móvil v1

Fecha: 2026-10-26  
Paquete: `Assets/_Drop/Radio_Elqui_Parche_Movil_v1.zip`

## Alcance

La intervención quedó limitada a Radio Elqui. No se modificaron otras aplicaciones del teléfono, escenas, prefabs ni recursos visuales como parte de esta integración. No se realizó commit ni push.

## Instalación segura

- Se extrajo y leyó `README.md` y `Docs/PRUEBAS.md` antes de instalar.
- `--dry-run`: **PASÓ** con el mensaje `OK: ambas fuentes son compatibles. No se modificó nada.`
- Respaldo generado antes de aplicar: `RadioElqui_Backups/MobileUI_20261026_014704/`.
- El instalador modificó exclusivamente:
  - `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`
  - `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`

## Correcciones integradas

- Navegación en dos filas de botones grandes y oscuros con texto blanco.
- Buscador visible antes del reproductor, campo amplio y acción `BUSCAR EN AUDIUS`.
- Tamaños localmente responsivos para Radio Elqui; no se alteró la tipografía global de las demás apps.
- Resultados con título, artista y acciones separados, dentro de un `ScrollRect` recortado por `RectMask2D`.
- Botones con mínimo físico aproximado de 46 px en las resoluciones pequeñas verificadas.
- Filtro de relevancia por título, artista y género, con tolerancia limitada a errores menores del artista.
- Se omiten pistas con `is_streamable=false` y resultados con relevancia cero.
- Mensajes distintos para fallo de red, límite HTTP 429, respuesta inválida y catálogo conectado sin coincidencias válidas.
- Se conservan Buscar, Cola, Playlists, Historial, repetición, archivos locales y persistencia atómica en `RadioElqui/musica_usuario.json`.

## Evidencia ejecutada

| Prueba | Estado | Resultado |
|---|---|---|
| Compilación `Assembly-CSharp-Editor.csproj` | PASÓ | 0 errores; 11 advertencias preexistentes/no bloqueantes de campos serializados o no usados. |
| Filtro compilado: `Kidd Voodoo` | PASÓ | Artista exacto: puntuación 120, aceptado. |
| Filtro compilado: `kid vodoo` | PASÓ | Error ortográfico menor: puntuación 60, aceptado. |
| Falsos positivos conocidos | PASÓ | `VooDooGod1`, `Voodoo Lirikae` y `JAIDPIT` obtuvieron puntuación 0 y fueron rechazados. |
| Audius en vivo: `Kidd Voodoo` | PASÓ | HTTP 200; 2 resultados recibidos; 0 relevantes después del filtro. |
| Audius en vivo: `kid vodoo` | PASÓ | HTTP 200; 35 resultados recibidos; 0 relevantes después del filtro. |
| Endpoint de audio Audius | PASÓ | `/v1/tracks/JajjkjY/stream`: HTTP 206, `audio/mpeg`, 1024 bytes de muestra. |
| 320×640, safe area conservadora 304×592 | PASÓ (cálculo) | Escala física 0,617; control 75 UI = 46,3 px físicos. |
| 360×800, safe area conservadora 344×736 | PASÓ (cálculo) | Escala física 0,717; control 64 UI = 45,9 px físicos. |
| 1080×1920, safe area conservadora 1032×1760 | PASÓ (cálculo) | Escala física 1,833; control 48 UI = 88 px físicos. |
| Contratos funcionales por código | PASÓ | Buscar, añadir/quitar cola, crear/reproducir playlist, borrar historial y cambiar repetición continúan enlazados. |

La simulación de resolución reproduce el ajuste de `CanvasScaler`, el escalado del panel dentro de `Screen.safeArea` y el cálculo responsivo propio de Radio Elqui. El contenido general y las listas internas siguen siendo desplazables y usan recorte.

## Pruebas no ejecutadas

| Prueba | Estado | Motivo |
|---|---|---|
| Revisión visual interactiva en Game View | NO EJECUTADO | Unity estaba abierto con una sesión del usuario; la automatización nativa de ventanas no estuvo disponible y no se cerró ni alteró esa sesión. |
| Unity Test Runner | NO EJECUTADO | La instancia abierta bloquea una ejecución batch segura del mismo proyecto. Las pruebas EditMode quedaron agregadas en `RadioElquiMobilePatchTests.cs` para ejecutarlas desde Test Runner. |
| APK y Android físico | NO EJECUTADO | `adb` no está disponible en PATH y no había dispositivo conectado verificable. |
| Audio audible en altavoz | NO EJECUTADO | Se verificó transporte HTTP y contenido MP3, pero la audibilidad requiere Play Mode o dispositivo. |
| Teclado virtual Android | NO EJECUTADO | Requiere APK/dispositivo real. |
| Estados sin red y HTTP 429 reales | NO EJECUTADO | No se forzó desconexión ni limitación del servicio externo. Los mensajes y la recuperación quedaron implementados por código. |

## Resultado Audius para el artista solicitado

Al momento de la prueba, Audius respondió correctamente, pero no entregó una coincidencia válida para `Kidd Voodoo` ni `kid vodoo`. Radio Elqui muestra un estado claro de catálogo sin coincidencias y no presenta las canciones de otros artistas que devolvió el buscador remoto. No se añadieron Spotify, YouTube ni otras fuentes no autorizadas.

