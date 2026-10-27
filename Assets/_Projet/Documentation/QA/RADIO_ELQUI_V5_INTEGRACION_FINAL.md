# Radio Elqui V5 — Integración final y QA

## Revisión contra `RadioElqui_V5_Unificada.zip` — 2026-10-27

- Estado revisado: `HEAD bb08a0acac0396021afa482e974d2dbd60b8f2a1`; árbol limpio antes de esta revisión.
- El instalador V5 se ejecutó en `--dry-run` contra el estado actual y se negó de forma segura con `Radio Elqui V5 ya fue integrado, no repetir`. No se volvió a aplicar ni se sobrescribieron archivos.
- Se detectó y corrigió una divergencia con el contrato V5-06: el merge conservaba respuestas sin relación textual con título/artista. `MergeForResults` vuelve a exigir `Score(query, item) > 0`, el test vuelve a comprobar el descarte y el máximo canónico queda en 55 resultados.
- Unity recompiló los cambios mediante la instancia ya abierta: backend de scripts `ExitCode: 0`, sin errores `CS` observados. El intento de automatizar el Test Runner de esa instancia quedó bloqueado porque el canal nativo de control de Windows no estaba disponible; por tanto, las 11 pruebas federadas que constan más abajo son evidencia anterior al ajuste de relevancia y deben reejecutarse.
- Sonda de red real del 2026-10-27: Audius y Openverse devolvieron audio MP3 válido. ccMixter devolvió 403 sin `Referer`; esto coincide con la limitación ya documentada y con la prueba funcional previa aprobada usando el encabezado requerido por ccMixter.
- Android continúa **NO EJECUTADO/BLOQUEADO**: `adb devices -l` no devolvió dispositivos conectados.
- El paquete descomprimido sigue dentro de `Assets/_Drop/RadioElqui_V5_Unificada_extracted` (26 archivos, 60.451 bytes) y está excluido de compilación mediante `RadioElquiV5PackageDisabled.asmdef`. Funciona como referencia, pero no cumple literalmente la instrucción de extraer fuera de `Assets`; no se eliminó porque ya forma parte de los commits del usuario.
- Esta revisión no creó commits ni hizo push. Los commits `7eeb9a44`, `d984ac71` y `bb08a0ac` ya existían al retomarse el trabajo.

Fecha de cierre: 2026-10-26  
Proyecto: `D:\escritorio\My project`  
Unity: `6000.6.2f1`  
Base auditada: `HEAD d984ac71dfc6d8578866950310a40b96e4a68b88`  
Respaldo previo: `RadioElqui_Backups/V5_20261026_175803/`  
Alcance: Audius + ccMixter + Openverse sobre `UnifiedMusicHub`, `CustomRadioManager`, `MusicSearchCoordinator`, `MusicRightsPolicy` y `PhoneUIController.MusicUnified`. No se modificó `SaveData.cs` ni sistemas de personajes.

## Veredicto

La integración queda **APROBADA en compilación, pruebas EditMode y reproducción real de MP3 de las tres fuentes** dentro del Editor de Unity. La búsqueda, la cola, la persistencia, la política de licencias y la UI única están integradas sobre el sistema musical existente.

Quedan como **NO EJECUTADOS** los controles que requieren dispositivo o una prueba específica: inspección visual móvil/Android, reproducción real de WAV/OGG, pausa y anterior/siguiente en audio remoto, y respuestas reales 429/5xx. No se declara PASS de esos puntos por código ni por HTTP 200.

## Estados usados

- **APROBADO**: comprobado con evidencia ejecutada.
- **FALLIDO**: se ejecutó y no cumplió.
- **NO EJECUTADO**: no se ejecutó en este entorno.
- **BLOQUEADO**: no se pudo ejecutar por una limitación externa o del entorno.

## Resumen de cumplimiento

| Requisito | Estado | Evidencia / nota |
|---|---|---|
| No crear un segundo sistema musical | APROBADO | Se conservaron `UnifiedMusicHub`, `CustomRadioManager`, `MusicSearchCoordinator`, `MusicRightsPolicy` y `PhoneUIController.MusicUnified`. La utilidad V5 solo aporta reglas compartidas. |
| Audius con streaming actual e `is_streamable` | APROBADO | `AudiusProvider` filtra `is_streamable`; audio real `gYr99` descargado y reproducido. |
| ccMixter solo CC BY | APROBADO | `CcMixterProvider` usa `lic=by` y valida la licencia; audio real CC BY reproducido. |
| Openverse solo CC0/CC BY | APROBADO | `OpenverseProvider` consulta `license=cc0,by` y valida la licencia; audio real CC0 reproducido. |
| Audiomack desactivado | APROBADO | `AudiomackProvider.IsEnabled == false`; el coordinador lo omite. |
| Búsqueda única, concurrente, progresiva y cancelable | APROBADO (código/EditMode) | Un solo `MusicSearchCoordinator`; consultas concurrentes, progreso y cancelación por generación. La suite federada valida merge, prioridad y pausa de API; la cancelación se revisó en código. |
| Deduplicación por título + artista normalizados | APROBADO (EditMode) | `RadioElquiFederatedTests.Merge_EliminaDuplicadosYRespetaPrioridadAudius`. |
| Prioridad Audius → ccMixter → Openverse | APROBADO (EditMode) | Misma prueba de merge y prioridad. |
| Conservar resultados aunque la consulta no aparezca en título/artista | APROBADO (EditMode) | `Merge_ConservaResultadosDelBuscadorAunqueNoCoincidanEnTitulo`. |
| Mostrar canción, artista, proveedor, género, disponibilidad, licencia y atribución | APROBADO (código/UI) | `MusicTrackList` muestra los campos; Openverse usa la atribución de su API. Ficha Openverse verificada: “Music Box”, jmggs@hotmail.com, CC0. |
| Reproducir MP3 por HTTPS con un solo `AudioSource` | APROBADO | 4/4 pruebas funcionales; Audius, ccMixter y Openverse descargaron, decodificaron y reprodujeron MP3. |
| Reproducir WAV/OGG por HTTPS | NO EJECUTADO | El reproductor acepta los formatos, pero la QA real solo usó MP3. No se declara PASS. |
| Pausa, seek y barra V4 | APROBADO (local + seek remoto) | MP3 local: pausa, reanudación y seek; Audius: seek real. La barra V4 se conserva en la UI. |
| Anterior/siguiente y pausa en remoto | NO EJECUTADO | Están cableados en la UI/Hub, pero la prueba funcional remota no los ejecutó. |
| Pista fallida oculta 5 min, conservada y sin bucles | APROBADO (EditMode) | `Failure_OcultaPistaYLaReapareceTrasVencimiento`; `HideFailedTrack` no elimina de cola, listas ni historial. Cooldown configurable: 300 s. |
| APIs 429, 5xx, timeout, JSON inválido y disponibilidad | APROBADO (código/EditMode); 429/5xx reales NO EJECUTADOS | 429 pausa 300 s; 5xx/errores usan backoff exponencial hasta 1800 s; timeout de proveedor 30 s; el fallo de una API no bloquea las demás. |
| Sin reintentos infinitos | APROBADO (código) | Backoff acotado y pausa temporal; no hay bucle de reintento inmediato. |
| UI única `Buscar` / `Cola` / `Listas` / `Historial` | APROBADO (código) | Las cuatro pestañas existen; no hay pestañas Spotify/YouTube. |
| UI móvil legible y sin reconstrucción total por update | APROBADO (código/EditMode) / NO EJECUTADO (visual) | `RadioElquiMobilePatchTests` 8/8; el render se dispara por evento con guardia `musicIsRendering`, no por frame. Falta inspección visual en dispositivo. |
| Persistencia exclusiva en `RadioElqui/musica_usuario.json` | APROBADO (código/EditMode) | `UnifiedMusicHub.SavePath` usa `Application.persistentDataPath/RadioElqui/musica_usuario.json`; no se modificó `SaveData.cs`. |
| Compatibilidad V2–V4 y campos nuevos | APROBADO (EditMode) | `MusicRightsPolicy.MigrateLegacy`, `VillaMusicLibraryData.version = 5`, `Clone` conserva `streamUrl`, `mediaType`, `licenseUrl`, `licenseCode` y `attribution`. |
| No borrar por fallos temporales | APROBADO (código/EditMode) | El fallo solo oculta de resultados; la pista permanece en cola, listas e historial. |
| No ejecutar el instalador V5 original | APROBADO | Se adaptó el código al HEAD; el paquete extraído se conserva fuera de la compilación. |
| No tocar personajes ni sistemas ajenos | APROBADO | Solo se modificaron archivos de música/UI/documentación. |
| No commit/push sin autorización | APROBADO para esta revisión | Esta revisión no creó commits ni hizo push; el estado recibido ya incluía commits posteriores. |

## Compilación y conflicto del paquete V5

Unity compiló el proyecto durante las ejecuciones finales sin errores `CS`. La suite federada final se ejecutó después de la limpieza y del ajuste del paquete V5: **11/11**.

El paquete original de `Assets/_Drop/RadioElqui_V5_Unificada_extracted` **no se borró**. Los dos scripts tracked que provocaban clases duplicadas se restauraron y se añadió `RadioElquiV5PackageDisabled.asmdef` con una define constraint no definida:

```text
RADIO_ELQUI_V5_PACKAGE_DISABLED
```

Así el paquete queda preservado como referencia, pero no participa en la compilación. Las pruebas del proyecto usan las implementaciones de `Assets/_Projet/Scripts`.

## Pruebas EditMode ejecutadas

Evidencias locales: `C:\Users\seba5\AppData\Local\Temp\opencode\radio_v5_qa\`.

| Suite | Resultado | Evidencia |
|---|---|---|
| `RadioElquiFederatedTests` (final, post-limpieza) | **11/11 aprobadas** | `federated_clean.xml` |
| `RadioElquiV3Tests` | 5/5 aprobadas | `VillaDelChef_Tests_RadioElquiV3Tests.xml` |
| `RadioElquiMobilePatchTests` | 8/8 aprobadas | `VillaDelChef_Tests_RadioElquiMobilePatchTests.xml` |
| `RadioElquiPlaylistImportTests` | 6/6 aprobadas | `VillaDelChef_Tests_RadioElquiPlaylistImportTests.xml` |
| `RadioElquiTimelineTests` | 5/5 aprobadas | `VillaDelChef_Tests_RadioElquiTimelineTests.xml` |
| `PhoneMusicTests` | 2/2 aprobadas | `VillaDelChef_EditorTests_PhoneMusicTests.xml` |

Total acumulado de las suites musicales: **37/37**. La suite federada final incluye las pruebas añadidas de licencia, versión y `Clone`.

Comando representativo:

```powershell
Unity.exe -batchmode -projectPath "D:\escritorio\My project" `
  -runTests -testPlatform EditMode `
  -testFilter "VillaDelChef.Tests.RadioElquiFederatedTests" `
  -testResults "...\federated_clean.xml" `
  -logFile "...\federated_clean.log"
```

## Sonda real de APIs y audio

Script: `C:\Users\seba5\AppData\Local\Temp\opencode\radio_v5_qa\probe_apis.py`

Resultados del 2026-10-26:

- **Audius**: búsqueda HTTP 200, 5 pistas, todas `is_streamable`. Stream de `gYr99`: HTTP 206, `audio/mpeg`, firma MP3 `494433...`.
- **ccMixter**: API HTTP 200 con JSON, pista CC BY. El audio directo devolvía HTTP 403/HTML sin `Referer`; con `Referer: https://ccmixter.org/` devolvió HTTP 206, `audio/mpeg`, firma MP3 `494433...`. Se conserva el `Referer` en el reproductor.
- **Openverse**: API HTTP 200, resultados CC0/BY. Audio de Freesound: HTTP 206, `audio/mpeg`, firma MP3 `fffb...`. La ficha `https://openverse.org/audio/eec0d244-b4e7-463b-81fe-1920abdf88e9` se cargó y mostró “Music Box”, jmggs@hotmail.com, CC0 y la atribución de Openverse. `curl`/`Invoke-WebRequest` recibe 403 de Cloudflare, pero la carga de página sí obtuvo el contenido; se considera verificada la ficha, no así una prueba automatizada de `curl`.

No se considera PASS únicamente por HTTP 200: se verificaron tipo de contenido, firma y decodificación dentro de Unity.

## Pruebas funcionales / audio real

Comando final:

```powershell
$env:RADIO_ELQUI_QA_MP3 = "...\local-qa.mp3"
$env:RADIO_ELQUI_QA_AUDIUS_ID = "gYr99"
Unity.exe -batchmode -projectPath "D:\escritorio\My project" `
  -runTests -testPlatform EditMode `
  -testFilter "VillaDelChef.Tests.RadioElquiTimelineFunctionalQaTests" `
  -testResults "...\functional_final2.xml" `
  -logFile "...\functional_final2.log"
```

Resultado final: **4/4 aprobadas**.

| Prueba | Resultado | Duración | Qué valida |
|---|---:|---:|---|
| `LocalMp3_LoadsAdvancesPausesAndSeeks` | APROBADO | 14,37 s | Carga local, duración > 30 s, pausa, reanudación y seek. |
| `AudiusStream_LoadsAdvancesAndAcceptsSeek` | APROBADO | 22,83 s | Descarga, decodificación, reproducción y seek real de Audius. |
| `CcMixterStream_LoadsAndPlays` | APROBADO | 16,93 s | Descarga con `Referer`, decodificación y reproducción CC BY. |
| `OpenverseStream_LoadsAndPlays` | APROBADO | 35,65 s | Descarga, decodificación y reproducción CC0. |

Evidencia de bytes de la ejecución funcional previa (misma ruta de descarga y decodificación; el XML final es `functional_final2.xml`, la evidencia de bytes está en `functional_all.log`):

| Fuente | Bytes descargados | Resultado de decodificación |
|---|---:|---|
| Audius `gYr99` | 6.212.205 | `Success` |
| ccMixter `fgr/768` | 304.528 | `Success` |
| Openverse Freesound | 1.682.889 | `Success` |
| MP3 local de QA | 1.682.889 | Carga local correcta |

La ejecución diagnóstica anterior fue **5/5** porque incluía `RawAudiusBuffer_InPlayMode`, una sonda de red cruda. Esa prueba se retiró de la suite final; `RadioElquiNetworkProbeTests.cs` se conserva en `RadioElqui_Backups/V5_20261026_175803/diagnostic_tests/`. La suite final valida la app, no la sonda aislada.

## Causa del fallo inicial de Audius y corrección

El primer intento remoto se cortaba después de `SendWebRequest`. La causa no era la URL ni el streaming: el host de prueba se creaba en la escena de arranque y Unity lo destruía al terminar la carga de escena, deteniendo la corrutina. La corrección de QA fue:

- Crear el host de prueba con `DontDestroyOnLoad`.
- Reutilizar el `CustomRadioManager` existente si ya estaba activo.
- Restaurar el host solo si lo creó la prueba.

Con eso, Audius descargó 6.212.205 bytes, decodificó y reprodujo. La prueba final ya no necesita la sonda cruda.

## Observaciones técnicas

- `CustomRadioManager` descarga el audio remoto a memoria con `UnityWebRequest.Get`, valida la firma, escribe un archivo temporal y decodifica localmente. Se descartaron `DownloadHandlerFile` y `DownloadHandlerAudioClip` remoto porque fallaban al escribir el stream en este entorno.
- El timeout manual de descarga y decodificación es de 30 s. `MusicSearchCoordinator` aplica 30 s por proveedor.
- Unity advierte que el header `Referer` es gestionado automáticamente. Se probó a quitarlo y ccMixter falló; por eso se conserva el header explícito. La advertencia es benigna y la prueba de ccMixter pasa.
- Openverse usa la atribución de su API y la ficha HTTPS. La ficha no es accesible por `curl` (403 de Cloudflare), pero sí se cargó el contenido de la página en la verificación de navegador.
- La UI usa `Buscar`, `Cola`, `Listas` e `Historial`; no hay pestañas Spotify/YouTube. La altura de tarjeta y licencia se ajustó para móvil.
- La persistencia es exclusiva de `Application.persistentDataPath/RadioElqui/musica_usuario.json`; no se tocó `SaveData.cs`.

## Pendientes y bloqueos

- **NO EJECUTADO**: inspección visual de la UI en móvil/Android. No hay `adb` ni dispositivo conectado; `AndroidPlayer` está instalado, pero no se hizo build/instalación.
- **NO EJECUTADO**: reproducción real de WAV y OGG. Solo se validó MP3.
- **NO EJECUTADO**: pausa y anterior/siguiente durante audio remoto; sí se validó pausa local y seek remoto en Audius.
- **NO EJECUTADO**: respuestas reales 429/5xx. El comportamiento está implementado y cubierto por pruebas de EditMode.
- **BLOQUEADO**: ficha Openverse por `curl` (403 Cloudflare); verificada por carga de página, no por cliente automatizado.
- No se ha hecho commit ni push. El árbol de trabajo contiene los cambios de integración y archivos nuevos sin trackear; se requiere autorización antes de commit.

## Archivos principales

Modificados:

- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/MusicSearchCoordinator.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/MusicProviderContracts.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/AudiusProvider.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`
- `Assets/_Projet/Scripts/Core/Editor/RadioElquiTimelineFunctionalQaTests.cs`

Nuevos:

- `Assets/_Projet/Scripts/Phone/RadioElquiFederatedProviders.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/CcMixterProvider.cs`
- `Assets/_Projet/Scripts/Phone/MusicProviders/OpenverseProvider.cs`
- `Assets/_Projet/Scripts/Core/Editor/RadioElquiFederatedTests.cs`
- `Assets/_Projet/Documentation/QA/RADIO_ELQUI_V5_INTEGRACION_FINAL.md`
- `Assets/_Drop/RadioElqui_V5_Unificada_extracted/RadioElqui_V5_Unificada/RadioElquiV5PackageDisabled.asmdef`

## Conclusión

La integración V5 está **APROBADA para el alcance ejecutado antes de la revisión del 2026-10-27**: compilación, 37/37 pruebas EditMode de música y 4/4 pruebas funcionales con reproducción real de MP3 desde Audius, ccMixter y Openverse, además de MP3 local. La corrección posterior de relevancia compila, pero su test federado queda pendiente de reejecución. No se declara cobertura total de Android, UI móvil visual, WAV/OGG ni controles remotos no ejecutados. Esta revisión no hizo commits ni pushes.
