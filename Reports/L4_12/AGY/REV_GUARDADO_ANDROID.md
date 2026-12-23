# REV_GUARDADO_ANDROID · Revisión del guardado en Android y PC

- **Fecha**: 2026-12-22
- **Agente**: SubQ Savant 1.4 Free (OpenCode)
- **Alcance**: revisión estática y corrección de `Assets/_Projet/Scripts/Save/` (`SaveManager.cs`, nueva suite EditMode). Sin ejecutar Unity, sin git, sin tocar arte, escenas, `SaveData`, su formato ni la ruta `villadelchef_save.json`.
- **Método**: lectura completa de `SaveManager.cs`, `SaveData.cs`, `SaveData_Serialization.cs` y `CharacterAffinityService.cs`; verificación cruzada de cada punto del checklist contra el código y contra las suites existentes (`SaveMigrationEditModeTests`, `SaveAndDishRecoveryEditModeTests`, `SaveCorruptForensicCopyEditModeTests`, `PulidoC2EditModeTests`, `GuardadoServicio2EditModeTests`). Cada afirmación de este informe se comprobó en el código; lo que resultó falso positivo no se modificó y se indica abajo.

---

## Resumen

| Punto del checklist | Veredicto | Evidencia |
| :--- | :--- | :--- |
| Autoguardado periódico, no por frame | **OK** | `SaveManager.cs:333-359` (`AutosaveLoop`, `WaitForSeconds`, gates `isSaveDirty` + `hasStartedGame`) |
| `OnApplicationPause(true)` guarda en Android | **OK** | `SaveManager.cs:362-379` (ya existía; ahora pasa por `SaveOnBackground`) |
| `OnApplicationFocus(false)` guarda en Android | **CORREGIDO** | Faltaba por completo; añadido en `SaveManager.cs:381-403` |
| `OnApplicationQuit` guarda en PC | **OK** | `SaveManager.cs:405-423` (`FinishSession(Application.isBatchMode)`) |
| Guardado atómico (temporal + reemplazo) | **CORREGIDO** | `SaveManager.cs:1065-1093`; se eliminó el fallback `File.Copy` que podía dejar el archivo a medias |
| Respaldo del save anterior y uso si el principal está corrupto, sin borrar | **OK** | `SaveManager.cs:521-582` (carga y respaldo), `917-942` (rotación), `944-1012` (copia forense) |
| Guardar dos veces seguidas no se pisa | **OK** | Rotación del `.bak` en `SaveManager.cs:917-942` + test existente `SaveMigrationEditModeTests.cs:390-410` |
| Batchmode nunca toca el save real | **OK** | `SaveManager.cs:111-139` (aislamiento), `366`, `400`, `417`, `1187` |
| Sin guardados durante la carga de escena que guarden datos vacíos | **OK** | `SaveManager.cs:908-913` (`PersistMigratedData`, no `SaveGame`), `1118-1162` (solo captura del restaurante en `02_Restaurant` y con layout inicializado) |

---

## Hallazgos

### H1 · REAL (CORREGIDO) · Android podía perder el progreso al perder foco sin pausa
- **Archivo:línea**: `Assets/_Projet/Scripts/Save/SaveManager.cs` (antes solo existía `OnApplicationPause`, líneas 361-379).
- **Problema**: `OnApplicationFocus(false)` no estaba implementado. En Android la app puede perder foco (permisos, multi-ventana, cortina de notificaciones, bloqueo de pantalla) sin que se entregue `OnApplicationPause`, y el sistema puede matar el proceso sin `OnApplicationQuit`. Solo se persistía por pausa o cierre.
- **Corrección** (`SaveManager.cs:381-403`):
  - Nuevo `OnApplicationFocus(bool hasFocus)`: al perder foco llama a `SaveOnBackground()`.
  - `SaveOnBackground()` centraliza el guardado de segundo plano con guardas: no escribir durante el cierre (`_applicationQuitting`), no escribir en batchmode (salvo el escape de pruebas), y no escribir una partida aún no iniciada (`currentSaveData == null || !hasStartedGame`) para no reemplazar un save existente con datos por defecto a medio inicializar.
  - `OnApplicationPause(true)` ahora usa el mismo helper (conserva el timestamp de pausa y la cancelación de movimiento de muebles).
  - `OnApplicationPause(true)` honra `ForceIgnoreBatchModeForTests`, igual que `ResolveSaveFilePath`, para poder ejercitar la ruta en pruebas batch sin tocar el save real (siempre con ruta temporal inyectada).

### H2 · REAL (CORREGIDO) · El fallback de guardado no era atómico en Android
- **Archivo:línea**: `Assets/_Projet/Scripts/Save/SaveManager.cs` (bloque de reemplazo de `SaveGame`, antiguo fallback `File.Copy(tempPath, saveFilePath, true)`).
- **Problema**: cuando `File.Replace` no está soportado (caso típico en plataformas móviles), se copiaba el temporal encima del principal. Un corte durante esa copia podía dejar el archivo principal truncado (solo recuperable por el `.bak`).
- **Corrección** (`SaveManager.cs:1065-1093`, usado en `1049` y `1214`): `CommitTempSave(tempPath, targetPath)` intenta `File.Replace` (atómico) y, si no está soportado o falla, hace reemplazo por **renombrado** (`File.Delete` + `File.Move` en el mismo directorio), que es atómico. Nunca deja el destino a medias.
- **Además**: ante un guardado fallido se elimina el `.tmp` huérfano (`SaveManager.cs:1226-1231`).

### H3 · REAL (CORREGIDO) · La rotación del `.bak` podía truncar el respaldo anterior
- **Archivo:línea**: `Assets/_Projet/Scripts/Save/SaveManager.cs:917-942`.
- **Problema**: el respaldo se escribía con `File.Copy(..., overwrite: true)` directamente sobre `.bak`. Una interrupción durante esa copia podía dejar el único respaldo válido truncado justo antes de reemplazar el principal.
- **Corrección**: se copia a `.bak.tmp` y se publica con `CommitTempSave` (reemplazo atómico o renombrado). El `.bak` queda siempre íntegro (el anterior o el nuevo). La validación previa del principal se conserva: si el principal es inválido, no se rota el respaldo.

### Observaciones (no corregidas, no son pérdida de datos demostrable)
- **O1 · Autoguardado con tiempo escalado**: `SaveManager.cs:349` usa `WaitForSeconds`, por lo que el autoguardado se detiene mientras `Time.timeScale = 0` (menú de pausa). No es pérdida de datos: la pausa de app, la pérdida de foco y el cierre guardan por sus propias rutas. No se cambió para no alterar el comportamiento existente sin un bug demostrable.
- **O2 · Ventana teórica durante la restauración de `02_Restaurant`**: si la app se pausa exactamente entre `Awake` y `Start` de la escena recién cargada, el capture independiente del plano (`FarmingManager`, `KitchenActor`, `ExpansionManager`) podría ver estado aún no hidratado. Las mitigaciones existentes son: captura acotada a `02_Restaurant`, bloque del plano solo con `FurnitureLayoutInitialized`, `FarmingManager` preserva el snapshot si no hay parcelas, y `hasStartedGame` evita escribir partidas no iniciadas. No se añadió un guard heurístico de "escena asentada" por no poder demostrar el repro y para no introducir un mecanismo de temporización nuevo. Queda documentado para una futura tarjeta si se reproduce.
- **O3 · `WaitForSeconds` y `autosaveIntervalSeconds = 0`**: si alguien pone 0 en el Inspector el bucle podría intentar guardar por frame. El valor por defecto es 60 y nada en código lo modifica; no se añadió clamp para no inventar comportamiento.

### Falsos positivos / verificados sin cambio
- **Doble guardado**: `TryUpdateBackup` valida el principal antes de rotar y `CommitTempSave` reemplaza siempre desde un temporal completo; dos guardados seguidos dejan principal = último y `.bak` = anterior (test existente `SaveMigrationEditModeTests.T7`, líneas 390-410). Con `OnApplicationFocus` + `OnApplicationPause` consecutivos el segundo guardado escribe el mismo estado sobre un archivo válido.
- **Batchmode**: `ResolveSaveFilePath` (`SaveManager.cs:111-139`) resuelve `temporaryCachePath/BatchmodeIsolation` cuando `Application.isBatchMode`; la pausa, el foco y el cierre no escriben en batch salvo el escape explícito de pruebas. No se tocó el save real.
- **Carga de escena / migración**: `MigrateSaveIfNeeded` ya no llama a `SaveGame()`; usa `PersistMigratedData` (`SaveManager.cs:908-913`), que escribe crudo sin recapturar managers de escena. La captura del restaurante solo ocurre en `02_Restaurant` (`1118-1119`) y el bloque del plano exige `FurnitureLayoutInitialized` (`1127`).
- **Save corrupto**: `LoadOrCreateData` conserva una copia forense del principal rechazado (`SaveManager.cs:549`, `944-1012`), carga el `.bak` (`553-579`) y el siguiente guardado no sobrescribe ese respaldo (`TryUpdateBackup` retorna mientras `RestoredFromBackup` sea true, `919`).

---

## Pruebas EditMode añadidas

Archivo nuevo: `Assets/_Projet/Scripts/Save/Editor/SaveManagerLifecycleEditModeTests.cs` (categoría `L4_12_SAVE_LIFECYCLE`). Usa un directorio temporal exclusivo por test (`Path.GetTempPath()/VDC_SaveLifecycleTests_<guid>`) y restaura los estáticos de `SaveManager` en `TearDown`.

1. `FocusLost_PersistsStartedGame`
2. `FocusGained_DoesNotSave`
3. `FocusLost_InBatchModeWithoutForce_DoesNotWrite`
4. `PauseStarted_PersistsStartedGame`
5. `FocusLost_BeforeStarted_DoesNotOverwriteExistingSave`
6. `ConsecutiveSaves_PreservePreviousBackup`
7. `CorruptPrimary_RestoresBackup_WithoutDeletingFiles`
8. `FinishSession_PcPathSaves`
9. `FinishSession_BatchModeDoesNotWrite`
10. `BatchMode_ResolvesToIsolationPath_NotPlayerSave`

> Nota de ubicación: la tarea restringía las ediciones a `Assets/_Projet/Scripts/Save/`; el proyecto no tiene asmdefs y usa carpetas `Editor/` para pruebas (p. ej. `Scripts/Workers/Editor/`), por eso la suite vive en `Scripts/Save/Editor/` y no en `Scripts/Core/Editor/`.

## Verificación pendiente

- **Unity / EditMode: NOT_RUN** en esta sesión (restricción explícita de no ejecutar Unity). Pendiente compilar y ejecutar la categoría `L4_12_SAVE_LIFECYCLE` y la suite existente `VDC_SAVE_FIXTURE_001_OC`.

## Archivos modificados

- `Assets/_Projet/Scripts/Save/SaveManager.cs`
- `Assets/_Projet/Scripts/Save/Editor/SaveManagerLifecycleEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/REV_GUARDADO_ANDROID.md` (este informe)

Sin cambios en `SaveData`, su formato, la ruta `villadelchef_save.json`, escenas, arte ni en áreas de otros agentes.
