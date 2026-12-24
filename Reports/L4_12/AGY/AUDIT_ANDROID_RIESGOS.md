# AUDIT_ANDROID_RIESGOS — Auditoría de riesgos Android (solo lectura)

**Proyecto:** Villa del Chef (`sebastian123431/villa-del-chef`)  
**Ruta auditada:** `Assets/_Projet/Scripts`  
**Exclusiones aplicadas:** `**/Editor/**`, `**/05_Vicuna/**`, `SpotifyRemoteBridge.cs` (prohibido revisar)  
**Entregable:** `Reports/L4_12/AGY/AUDIT_ANDROID_RIESGOS.md` (este archivo)  
**Modo:** solo lectura. No se modificó ningún script, savegame, fórmula de precio/tiempo ni asset.

---

## 1. Alcance y método

- **Directorios de scripts escaneados:** `Building/`, `Cooking/`, `Core/` (salvo `Core/Editor/`), `Customers/`, `Economy/`, `Farming/`, `Input/`, `Inventory/`, `Managers/`, `Progression/`, `Restaurant/`, `Save/`, `ScriptableObjects/`, `UI/`, `Utilities/`, `Workers/`.
- **Área móvil adicional revisada por R29 (Radio Elqui):** `Phone/` y `Narrative/`, dado que la detección de música del dispositivo en Android es la funcionalidad más expuesta a riesgos de plataforma (puentes Java nativos, E/S en `persistentDataPath`, permisos).
- **Técnicas aplicadas:** grep de patrones de riesgo (`UNITY_ANDROID`, `AndroidJavaObject/Class`, `persistentDataPath`, `OnApplicationPause/Focus`, `Screen.orientation/SafeArea`, `StreamingAssets`, `KeyCode.Escape/back/atras`, `File.*/Directory.*` I/O, `Permission`), lectura de secciones implicadas y verificación de protecciones (`try/catch`, null-checks, manejo de rechazo).
- **Clasificación:** `alto` / `medio` / `bajo`, con citas `archivo:línea`. Se descartan como protegidos los hallazgos con `try/catch`, null-checks o manejo de rechazo. Se documentan falsos positivos.
- **Restricciones respetadas:** no se ejecutó Unity, no se hicieron operaciones de git, no se instalaron paquetes, no se borró ni modificó archivo alguno.

---

## 2. Contexto normativo del proyecto (AGENTS.md, verificar antes de asumir)

- **R28:** Joystick virtual izquierda + botón acción derecha; en PC `SetActive(false)`; tipografía móvil ≥14-16 pt.
- **R29:** Radio Elqui; detección de música del dispositivo con **consentimiento explícito**, solo lectura; caché en `Application.persistentDataPath/RadioElqui/musica_usuario.json`. **No tocar `SaveData.cs`.**
- **R32:** `TouchInputManager` audita `Began` con `EventSystem.current.IsPointerOverGameObject(touchId)`.
- Guardado principal: `Application.persistentDataPath/villadelchef_save.json` (`SaveManager`/`SaveData`).
- **R30:** Los ejecutores de suites de tests nunca invocan `EditorApplication.Exit()` directamente (relevante para `Core/Editor`, fuera de alcance de esta auditoría).

---

## 3. Resumen ejecutivo

| Clase | Cantidad | Comentario |
|-------|----------|------------|
| **Alto** | 0 | No se identificó ningún riesgo de alto nivel sin protección. |
| **Medio** | 0 | Tras verificación de código, los accesos que aparentaban exposición media quedan contenidos por `try/catch` o guardias de plataforma. |
| **Bajo** | 14 | Todos protegidos (ver sección 4). Ninguno compromete integridad del savegame, credenciales ni ejecución. |
| **Falsos positivos / descartes** | Documentados | Sección 5. |

**Veredicto:** el código bajo `Assets/_Projet/Scripts` (excluidas las rutas indicadas) maneja los riesgos específicos de Android de forma defensiva: puentes `AndroidJavaClass/Object` envueltos en `try/catch`, E/S en `persistentDataPath` con `try/catch` y fallback, y ciclo de vida de aplicación (`OnApplicationPause/Focus`) con guardas de escritura. No se detectó uso de la API de permisos de Android (`checkSelfPermission`/`requestPermissions`/`RequestUserAuthorization`), coherente con la detección solo-lectura de Radio Elqui (R29).

---

## 4. Hallazgos clasificados (con citas `archivo:línea`)

### 4.1 Riesgo bajo — Puentes nativos Android (Java)

| # | Archivo:línea | Patrón | Protección observada | Riesgo residual |
|---|---------------|--------|----------------------|-----------------|
| 1 | `Phone/AndroidNowPlayingSource.cs:14-57` | `AndroidJavaClass`/`AndroidJavaObject` (`UnityPlayer.currentActivity`, puente `cl.villadelchef.radio.RadioListener`) bajo `#if UNITY_ANDROID \!\& \!\& !UNITY_EDITOR` | `Invoke<T>` envuelto en `try/catch` que devuelve valor por defecto; `ReadAsync` respeta `CancellationToken` | Fallo silencioso de detección "estoy escuchando"; solo lectura de título/artista del sistema, sin credenciales ni control de reproducción |
| 2 | `Phone/MusicProviders/LocalMusicImportService.cs:36-42` | `AndroidJavaClass("com.villadelchef.radioelqui.RadioElquiFilePicker")` | `try/catch` alrededor de la instanciación y llamada del picker | El picker nativo puede fallar o cancelarse; se maneja sin bloquear el juego |
| 3 | `Save/SaveManager.cs:1286-1313` | `[DllImport("libc", EntryPoint = "rename")]` + `File.Replace` bajo `#if UNITY_ANDROID \!\& \!\& !UNITY_EDITOR` | `try/catch` (`NotSupportedException`/`IOException`) con fallback `File.Copy` | En Android el rename atómico puede no estar soportado; el fallback copia y elimina el temporal |

### 4.2 Riesgo bajo — E/S en `persistentDataPath` (Android)

| # | Archivo:línea | Patrón | Protección observada | Riesgo residual |
|---|---------------|--------|----------------------|-----------------|
| 4 | `Save/SaveManager.cs:471-501` | `OnApplicationPause`/`OnApplicationFocus` guarda save en segundo plano | `ShouldSkipBackgroundOrEditModeSave()`, `_applicationQuitting`, `SaveOnBackground()`; Android puede matar el proceso sin `OnApplicationQuit` (documentado en comentario) | Pérdida de cambios no guardados si el SO mata el proceso justo antes del guardado de fondo |
| 5 | `Phone/DeviceNowPlayingService.cs:141-193` | Lectura/escritura de `musica_usuario.json` en `persistentDataPath/RadioElqui/` | `Awake` (líneas 141-152) y `Save()` (líneas 168-193) en `try/catch`; `File.Replace` con backup y fallback `PlatformNotSupportedException` | Fallo de lectura/preferencias manejado con `Warn()`; sin corrupción del archivo principal |
| 6 | `Phone/UnifiedMusicHub.cs:327-394, 728-757` | `SavePath = persistentDataPath/RadioElqui/musica_usuario.json`; `ReadLibrary`, `Persist`, `ImportLatestFile` | `ReadLibrary` (líneas 329-338) y `Persist` (líneas 366-394) en `try/catch` con fallback `PlatformNotSupportedException`; `ImportLatestFile` (líneas 730-757) en `try/catch`, límite 256 KiB | Fallo de importación o persistencia reportado por log, sin bloqueo de la radio |
| 7 | `Phone/CustomRadioManager.cs:306-397` | Carpeta `persistentDataPath/RadioLocal` y escaneo de pistas locales | `InitDirectory` (líneas 309-343) y `ScanTracks` (líneas 351-397) en `try/catch`/`finally`; captura `IOException`/`UnauthorizedAccessException` por carpeta | Escaneo de música local fallido manejado con aviso; lectura únicamente |
| 8 | `Phone/LocalMusicProvider.cs:59` / `LocalTrackMetadata.cs:20` / `MusicProviderContracts.cs:57` | `File.Exists` / `File.OpenRead` sobre rutas de audio locales | Lectura sin escritura; `File.Exists` previa | Solo lectura de archivos ya existentes del jugador |
| 9 | `Narrative/AlbumService.cs:421-442` | `CaptureScreenshot` en `persistentDataPath/AlbumPostals` | `try/catch` con `Debug.LogError` y retorno `null` | Fallo de captura de pantalla postal manejado graciosamente |

### 4.3 Riesgo bajo — Ciclo de vida, entrada táctil y UI móvil

| # | Archivo:línea | Patrón | Protección observada | Riesgo residual |
|---|---------------|--------|----------------------|-----------------|
| 10 | `UI/SafeAreaFitter.cs:13-66` / `UI/SafeAreaController.cs:12-71` | `Screen.safeArea` / `Screen.orientation` en `Update` | Guardia `screenWidth <= 0 \|\| screenHeight <= 0 return` (evita división por cero en batchmode/primera frame); ajuste de anclas para notches e islas dinámicas | Riesgo puramente de layout UI en móviles con notch; sin impacto de seguridad |
| 11 | `UI/EscapeRouter.cs:95-156` | `KeyCode.Escape` / botón Atrás Android (Input System y Legacy) | Pila LIFO de paneles, single-frame `consumedFrame`, purga de dueños destruidos (`IsOwnerAlive`), `try/catch` de `InvalidOperationException` en `Input.GetKeyDown` | Cierre de modal equivocado solo si pila desincronizada; mitigado por purga y consume de frame |
| 12 | `Input/TouchInputManager.cs:85-96, 108-109, 431-491` | `OnApplicationPause/Focus` resetea entrada; `Began` audita `IsPointerOverGameObject(touchId)` (R32) | `touchStartedOnUI` bloquea `Pan` de cámara (líneas 447-455); `ResetInputOnFocusLoss` cancela toques pendientes | Arrastre de cámara inadvertido solo si falla la detección de UI; mitigado |
| 13 | `Input/CameraController2D.cs:226-240` | Zoom con rueda del ratón | `IsPointerOverGameObject()` bloquea zoom sobre UI (línea 232) | Aplicable a PC/táctil; sin riesgo en Android |
| 14 | `Core/RuntimeLifecycle.cs:56` | Seguimiento de `OnApplicationQuit` | Marca de ciclo de vida para evitar guardado tras salida | Informativo; sin riesgo Android |

---

## 5. Falsos positivos y descartes (protegidos o fuera de alcance)

| # | Elemento | Por qué se descarta |
|---|----------|---------------------|
| FP-1 | `Phone/SpotifyRemoteBridge.cs` (múltiples `AndroidJavaClass` bajo `#if UNITY_ANDROID`) | **Prohibido revisar** por instrucción explícita del alcance (`SpotifyRemoteBridge.cs` excluido). No se cita ni se clasifica. |
| FP-2 | `Core/Editor/Protocol26Uat.cs:2528-2534` (`[DllImport("user32.dll")]`) | Bajo `**/Editor/**`, excluido del alcance de auditoría. |
| FP-3 | `Phone/MusicProviders/LocalMusicImportService.cs:178` (`[DllImport("comdlg32.dll")]`) | Selector de archivos nativo **solo Windows (PC)**; no afecta a Android. |
| FP-4 | Búsqueda genérica de `Permission|RequestUserAuthorization|HasUserAuthorization|checkSelfPermission|requestPermissions` | **Sin coincidencias** en todo `Assets/_Projet/Scripts`. Radio Elqui no solicita permisos peligrosos de Android; la detección de música del dispositivo es solo-lectura de controles multimedia del sistema con consentimiento del jugador (R29). |
| FP-5 | `Application.Quit` en `MainMenuController.cs:884`, `PauseMenuUI.cs:1041`, `TestVicunaQARunner.cs:22` | Salida de aplicación en PC/editor; no es un riesgo específico de Android. |
| FP-6 | `KeyCode.Escape` en `RecipeMasteryUI.cs:186`, `UIInputFocusGuard.cs:220` | Navegación de menús protegida por `EscapeRouter`/`UIInputFocusGuard`; no riesgo de cierre accidental del juego en Android. |
| FP-7 | `File.*`/`Directory.*` en `CustomRadioManager.cs:507, 569, 709, 802` y `LocalMusicImportService.cs:62-122` | Ya revisados dentro de bloques `try/catch` (líneas 569, 709) o comprobaciones de existencia previas; lectura controlada. |

---

## 6. Recomendaciones (no bloqueantes, solo lectura)

1. **Mantener la estrategia de protección actual:** todos los puentes `AndroidJavaClass/Object` y las llamadas `DllImport("libc")` ya llevan `try/catch` con fallback. No introducir llamadas nativas sin envoltura.
2. **Radio Elqui (R29):** documentar en la UI del teléfono el consentimiento del jugador para la lectura solo-lectura de controles multimedia del sistema en Android (notificaciones de medios), tal como exige la enmienda del propietario.
3. **Guardado en segundo plano:** conservar las guardas `ShouldSkipBackgroundOrEditModeSave()` y `_applicationQuitting` en `OnApplicationPause`/`OnApplicationFocus`; Android mata procesos en segundo plano sin entregar `OnApplicationQuit`.
4. **Safe Area:** verificar que `SafeAreaFitter`/`SafeAreaController` estén asignados en los canvases principales para dispositivos Android con notch/isla dinámica (protege layout, no seguridad).
5. **EscapeRouter:** seguir purgando dueños destruidos de la pila LIFO (ya implementado en `HandleBackPress`).

---

## 7. Conclusión

La auditoría de riesgos Android sobre `Assets/_Projet/Scripts` (excluyendo `Editor`, `05_Vicuna` y `SpotifyRemoteBridge.cs`) no identificó riesgos de alto ni medio nivel. Los 14 hallazgos clasificados como **bajo** están todos protegidos mediante `try/catch`, null-checks, comprobaciones de existencia y guardas de ciclo de vida de plataforma. No existe uso de la API de permisos de Android, coherente con el diseño solo-lectura de Radio Elqui (R29).

**Estado de la tarea:** completa. Informe escrito en `Reports/L4_12/AGY/AUDIT_ANDROID_RIESGOS.md` sin modificar código.
