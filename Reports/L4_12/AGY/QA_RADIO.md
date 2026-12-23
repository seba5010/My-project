# QA_RADIO — Auditoría Radio Elqui (Móvil y PC)

**Fecha:** 2026-12-22  
**Alcance:** `PhoneUIController.MusicUnified.cs`, `UnifiedMusicHub.cs`, `CustomRadioManager.cs`, `PlaylistImportParser.cs` y `Assets/_Projet/Scripts/Phone/MusicProviders/*`.  
**Exclusiones respetadas:** No se ejecutó Unity, no se ejecutaron comandos destructivos de `git`, no se tocó `SpotifyRemoteBridge.cs`, `SaveData.cs`, arte `.png` ni escenas `.unity`.

---

## 1. Verificación de Contrato (R29, R27, R28)

| Requisito | Estado | Evidencia (`archivo:línea`) |
|---|---|---|
| Nombre canónico **Radio Elqui** en tile y cabecera | OK | Tile en `PhoneUIController.cs:1307` (`"Radio Elqui"`); cabecera en `PhoneUIController.MusicUnified.cs:76` (`BeginScreen(View.Musica, "RADIO ELQUI")`) y `:179` (`"RADIO ELQUI  •  AHORA SUENA"`). |
| Ninguna mención visible a Spotify o YouTube | OK | Búsqueda en todos los scripts de Radio/Música: únicamente en comentarios XML (`UnifiedMusicHub.cs:53,630`, `PlaylistImportParser.cs:10`); 0 menciones visibles en UI. |
| Solo fuentes Audius, ccMixter CC BY, Openverse CC0/CC BY y locales | OK | `UnifiedMusicHub.cs:115-122` registra `AudiusProvider`, `CcMixterProvider`, `OpenverseProvider`, `LocalMusicProvider` y `AudiomackProvider` (`AudiomackProvider.cs:15` con `IsEnabled => false`). `MusicRightsPolicy.CanPlay` (`MusicProviderContracts.cs:54-65`) restringe a esas mismas 4 fuentes. |
| Persistencia atómica exclusiva en `persistentDataPath/RadioElqui/musica_usuario.json` | OK | `UnifiedMusicHub.cs:106` (`SavePath`) y `:326-349` (`Persist()` usa `.tmp` + `File.Move`/`File.Replace` con respaldo `.previous` y fallback `File.Copy`). `SaveData.cs` intacto. |
| Parser CSV/TXT con `Unquote` simétrico (nunca `Trim` de comillas) | OK | `PlaylistImportParser.cs:103-111` (`Unquote` comprueba `StartsWith("\"") && EndsWith("\"")`). |
| Pausa del juego silencia la radio y al reanudar vuelve | OK | `CustomRadioManager.cs:185` (`ignoreListenerPause = true`), `:210-246` (`SetMenuPaused`, `SetAppSuspended`, `ApplyPlaybackPause`), coordinado desde `PauseMenuUI.cs:806-829` y `AudioManager.cs:196-206`. |
| Fuentes mínimo 14 pt, sin cuadros blancos, scroll con `RectMask2D` | OK (tras fix) | `MusicReadableFont` (`PhoneUIController.MusicUnified.cs:45-49`) y `AddLabel`/`AddFullText` (`PhoneUIController.cs:3574,3598`) garantizan `>= 15 pt`. `MusicTrackList` (`PhoneUIController.MusicUnified.cs:465`) usa `RectMask2D`. Botones usan color explícito sin cuadros blancos. |

---

## 2. Hallazgos y Correcciones Aplicadas

### H1 — `UnifiedMusicHub.cs:693-748` (`ResolveSelectedPlaylist` / `ResolveImports`): Sin manejo de red caída/errores de API ni snapshot de colección
- **Hallazgo:** Al resolver coincidencias de una playlist importada contra Audius:
  1. No consultaba `RadioElquiFederatedProviders.CanQueryApi("audius")` antes de iniciar.
  2. Ante fallos consecutivos de red o HTTP `>= 400` / `429`, no abortaba ni registraba `HideFailedApi`, pudiendo lanzar hasta 50 peticiones seguidas (con timeout de 12 s cada una) y cerrando con `"Listo: 0 coincidencias exactas..."` sin avisar del error de red/API.
  3. Iteraba `playlist.tracks` directamente con `foreach`, arriesgando `InvalidOperationException` si se modificaba la lista durante la corrutina.
- **Corrección:** En `UnifiedMusicHub.cs`:
  - `ResolveSelectedPlaylist()` verifica `RadioElquiFederatedProviders.CanQueryApi("audius")` y muestra aviso inmediato si está en pausa.
  - `ResolveImports()` itera sobre una copia `new List<VillaMusicTrack>(playlist.tracks)`, registra éxitos (`MarkApiSuccess`) y fallos (`HideFailedApi`), aborta al primer `429` o tras 2 fallos consecutivos mostrando un aviso claro de conexión/API en `info`.

### H2 — `UnifiedMusicHub.cs:427`: `ShowLocalLibrary()` sin guarda nula para `radio`
- **Hallazgo:** `ShowLocalLibrary()` invocaba `radio.ScanTracks()` sin comprobar `radio == null` (a diferencia del resto de métodos de `UnifiedMusicHub.cs`).
- **Corrección:** Añadida guarda `if (radio == null)` con aviso `"Biblioteca local no disponible."` y retorno seguro.

### H3 — `AudiusProvider.cs:71-73`, `CcMixterProvider.cs:63-65`, `OpenverseProvider.cs:63-65`: Mensaje `"HTTP 0"` cuando no hay red o hay timeout
- **Hallazgo:** Cuando `web.responseCode == 0` (sin conexión, DNS o timeout), los tres proveedores mostraban `"... no disponible (HTTP 0)."` en lugar de un aviso claro para el jugador.
- **Corrección:** Cuando `web.responseCode == 0`, devuelven `"<Proveedor>: sin conexión o tiempo de espera agotado."`.

### H4 — `PhoneUIController.MusicUnified.cs:379-435` (`RenderMusicPlaylists` y `RenderMusicImporter`): Alturas fijas menores que `MusicControlHeight()` en móvil
- **Hallazgo:** `RadioElquiNewList` (`128`), `NewListRow` (`50`), `RadioElquiLists` (`50 + count * 49`), `ListRow` (`42`), `RadioElquiImport` (`440`), `ImportName` (`48`) e `ImportActions` (`42`) usaban alturas fijas, mientras los botones e inputs internos usan `MusicControlHeight()` (hasta `76 px` en móvil), provocando recorte/desborde vertical en pantallas móviles.
- **Corrección:** Parametrizadas esas filas y tarjetas con `float controlHeight = MusicControlHeight();` manteniendo paridad con `RenderMusicPlayer` y `RenderMusicSearch`.

---

## 3. Pruebas EditMode

- Creado `Assets/_Projet/Scripts/Core/Editor/QaRadioEditModeTests.cs` (`[Category("VDC_QA_RADIO")]`) con 5 pruebas:
  - `PlaylistImportParser_UnquoteSymetric_PreservesInternalQuotes`
  - `Providers_OnlyAuthorizedSourcesEnabled_AudiomackDisabled`
  - `UnifiedMusicHub_SavePathAndOfflineBackoff_ShowsClearWarningWithoutFreeze`
  - `RadioElquiUI_FontsMin14_RectMask2D_NoWhitePlaceholders_NoForbiddenBrands`
  - `RadioPauseAndAudioPlayback_SkipsRealAudioInBatchmode` (usa `Assert.Ignore` cuando `Application.isBatchMode` es `true`).
- **Estado de ejecución:** `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
