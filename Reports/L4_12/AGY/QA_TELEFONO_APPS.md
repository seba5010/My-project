# QA_TELEFONO_APPS — Revisión, Corrección y Pruebas

**Fecha**: 2026-12-24  
**Alcance**: Apps del teléfono dentro de `02_Restaurant` (excepto Tienda):
- Mensajes (`PhoneMessageUI`, `VillageMessageService`)
- Misiones (navegación en `PhoneUIController.Missions.cs`)
- Paquetes (`PhoneUIController.ShowPaquetes`)
- Radio Elqui (`PhoneUIController.MusicUnified.cs`, `CustomRadioManager`, `UnifiedMusicHub`, R29)
- Navegación general de `PhoneUIController` (`TogglePhone`, `OpenToView`, `NavigateBack`, `EscapeRouter`, `phoneTab`)

---

## 1. Hallazgos y Correcciones Aplicadas

### 1.1. Botón Volver / Atrás en detalle compacto de Mensajes (`PhoneMessageUI` + `PhoneUIController`)
- **Problema**: En vista compacta (`IsCompactLayout() == true` en móvil apaisado), al abrir el detalle de un mensaje (`_compactDetail = true`), pulsar el botón `<` del teléfono o Atrás de Android (`EscapeRouter`) llamaba a `PhoneUIController.NavigateBack()` y salía directo a `View.Inicio` en lugar de volver a la lista de mensajes. Además, `HandleBackButtonClose()` no verificaba `AlbumUI.IsVisible` cuando el álbum estaba abierto sobre el teléfono.
- **Corrección**:
  - Se agregó `PhoneMessageUI.TryNavigateBack()` en `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs` para volver primero a la lista (`ShowMessageList()`) si `_compactDetail` está activo.
  - En `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `NavigateBack()` consulta `PhoneMessageUI.TryNavigateBack()` cuando `currentView == View.Mensajes`, y `HandleBackButtonClose()` respeta `AlbumUI.IsVisible`.

### 1.2. Tolerancia a texto nulo en lista de Mensajes (`PhoneMessageUI`)
- **Problema**: En `CreateMessageListItem`, `msg.text.Length` podía lanzar `NullReferenceException` si un mensaje guardado o de prueba llegaba con `text == null`.
- **Corrección**: Se normalizó con `string safeText = msg.text ?? string.Empty;` en `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`.

### 1.3. Ciclo de guardado/carga y rehidratación en `VillageMessageService`
- **Problema**:
  1. `BindSaveLifecycle()` solo se invocaba en `Start()`. Si `SaveManager.Instance` se creaba después o cambiaba entre escenas, `OnSaveGame`/`OnLoadGame` podían quedar sin enlazar.
  2. `BindSaveLifecycle()` rehidrataba `CurrentSave.villageMessages` siempre que `_messages.Count == 0`, lo que podía resucitar mensajes si el jugador había eliminado todos los mensajes de la bandeja antes de guardar.
- **Corrección**:
  - Se añadió el flag `_hasHydratedFromSave` en `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs` (marcado en `OnLoadGame` y reiniciado solo al cambiar la instancia de `SaveManager`).
  - Se invocó `BindSaveLifecycle()` también en `HandleSceneLoaded`.

### 1.4. Texto cortado en estado vacío de Paquetes (`PhoneUIController.ShowPaquetes`)
- **Problema**: En `EmptyParcelsCard` (`childControlHeight = false`), el subtítulo de 2 líneas `"Compra en la Tienda Online y tus ingredientes llegarán en paquete."` tenía `preferredHeight = 22` con `VerticalWrapMode.Truncate`, cortando la segunda línea.
- **Corrección**: Se amplió la altura de la etiqueta a `48` px en `Assets/_Projet/Scripts/UI/PhoneUIController.cs`.

---

## 2. Verificaciones Sin Hallazgos Bloqueantes

- **Apps abiertas debajo de otra**: Todas las vistas internas (`ShowHome`, `ShowMissions`, `ShowPaquetes`, `ShowMessages`, `ShowMusic`) pasan por `BeginScreen`, que invoca `ClearContent()` y desactiva/destruye los hijos de `screenContent`.
- **Misiones (navegación)**: `OpenToView(View.Misiones)`, `OpenTrackedMission`, las pestañas (`Historia`, `Comerciantes`, `Diarias`, `Hechas`) y `NavigateBack()` hacia `View.Inicio` operan correctamente sin dejar vistas superpuestas.
- **Radio Elqui (R29)**:
  - Única interfaz de música visible (**Radio Elqui**), sin pestañas ni UI de Spotify/YouTube (`SpotifyRemoteBridge.cs` intacto bajo `VDC_ENABLE_STREAMING_BRIDGES`; `AudiomackProvider.IsEnabled == false`).
  - Persistencia aislada en `Application.persistentDataPath/RadioElqui/musica_usuario.json` (`UnifiedMusicHub.SavePath` y `DeviceNowPlayingService`), sin tocar `SaveData`.
  - Pausa silencia música y radio: `PauseMenuUI.Pause()` llama a `CustomRadioManager.SetMenuPaused(true)` y activa `AudioManager.MenuPaused = true`; `CustomRadioManager.ApplyPlaybackPause` pausa `radioSource` y `LoadAndPlayRoutine` difiere la reproducción mientras `menuPaused || appSuspended`.
- **Tipografía >= 14 pt y R27 (cuadros blancos)**:
  - `PhoneUIController` (`AddLabel`/`AddFullText` con mínimo 15 pt), `PhoneMessageUI` (mínimo 14 pt) y `PhoneUIController.MusicUnified` (`MusicReadableFont` con mínimo 14 pt) cumplen el mínimo en móvil.
  - Avatares/iconos sin sprite se ocultan (`enabled = false`); `CreateAppTile` usa `FallbackGlyph` cuando `icon == null`.
- **Pestaña `phoneTab`**: `ApplySafeArea()` posiciona `phoneTab` en la esquina inferior derecha dentro de `Screen.safeArea` y `HandleBuildModeToggled` la oculta en modo construcción.

---

## 3. Pruebas EditMode Agregadas

Archivo creado: `Assets/_Projet/Scripts/Core/Editor/TelefonoAppsEditModeTests.cs` (`[Category("QA_TELEFONO_APPS")]`):
1. `Navigation_OpenSwitchApps_BackAndEscapeRouter_NeverLeavesOldAppUnderneath`: apertura, cambio entre Misiones/Paquetes/Mensajes sin vistas superpuestas, botón Atrás con `EscapeRouter.HandleBackPress(true)` hacia Inicio y cierre desde Inicio.
2. `Messages_CompactDetail_BackButtonReturnsToListBeforeHome`: retorno desde detalle compacto de `PhoneMessageUI` a la lista antes de volver a Inicio, tolerancia a `text = null`, fuentes >= 14 pt y sin cuadros blancos R27.
3. `VillageMessageService_DeduplicatesAndPersistsReadAndDeletedAcrossReload`: deduplicación por `messageId`, persistencia de `isRead` tras `OnSaveGame`/`OnLoadGame` y no rehidratación de mensajes eliminados en `BindSaveLifecycle`.
4. `Paquetes_EmptyState_NoClippedText_Min14Pt_AndNoWhitePlaceholders`: altura suficiente en `EmptyParcelsCard` (>= 44 px), fuentes >= 14 pt y sin cuadros blancos R27.
5. `RadioElqui_R29_PauseSilencesRadio_NoSpotifyOrYouTube_Min14Pt`: ruta `RadioElqui/musica_usuario.json`, silencio en pausa con `SetMenuPaused`, ausencia de Spotify/YouTube en UI, fuentes >= 14 pt y sin cuadros blancos R27.

*(Nota: No se ejecutó Unity ni el runner EditMode por restricción de la tarea.)*

---

## 4. Verificación de Compilación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py`  
Código de salida: `0`

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (120 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```

---

## 5. Archivos Modificados / Creados

- `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs`
- `Assets/_Projet/Scripts/Core/Editor/TelefonoAppsEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/QA_TELEFONO_APPS.md` (nuevo)
