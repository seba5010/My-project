# Revisión — Recuperación de guardado

## Alcance
- Código revisado: `Assets/_Projet/Scripts/Save/SaveManager.cs` (cambio de recuperación descrito en `Reports/L4_12/AGY/RECUPERACION_GUARDADO.md` + interacción con el guardado diferido ya presente).
- Pruebas revisadas: `Assets/_Projet/Scripts/Core/Editor/RecuperacionGuardadoEditModeTests.cs`.
- No se ejecutó Unity ni compilación en Unity Editor (restricción). No se usó `git diff` por falta de shell en este entorno; el cambio se aisló contrastando el reporte de Codex con el código actual (`TryPreserveCorruptSave`, `CanReplacePrimary`, flags `pendingPrimaryCopy/pendingBackupCopy`, uso en carga/guardado/migración).

## Hallazgos

### 1) Confirmado y corregido: `.bak.tmp` huérfano si fallaba la publicación del respaldo
- **Evidencia:** `TryUpdateBackup()` hacía `File.Copy(saveFilePath, backupTempPath, true); CommitTempSave(backupTempPath, backupPath);` sin limpieza del temporal. `CommitTempSave()` puede lanzar excepción (fallo de `File.Replace`/`File.Move` o restauración). En ese caso `TryUpdateBackup()` capturaba y solo logueaba, dejando `villadelchef_save.json.bak.tmp` en disco.
- **Riesgo:** acumulación de archivo temporal residual (un archivo por fallo de publicación; se sobrescribiría en el siguiente intento, pero quedaba huérfano si no había más intentos o si fallaba antes de copiar).
- **Fix mínimo:** en `TryUpdateBackup()` se envolvió la copia/publicación del respaldo en `try/finally` y se elimina `backupTempPath` si queda.

### 2) Confirmado y corregido: respaldo corrupto podía quedar como `.bak` tras recuperar ambos archivos dañados
- **Evidencia:** cuando principal y respaldo estaban dañados, `LoadOrCreateDataCore()` preservaba copias forenses (si tenía éxito) y llamaba a `CreateDefaultSave() -> SaveGame()`. `SaveGame()` ejecuta `TryUpdateBackup()` antes de publicar el nuevo principal. `TryUpdateBackup()` leía el principal *en disco* (aún corrupto en ese momento), fallaba la validación y retornaba sin tocar el `.bak`; luego `SaveGame()` publicaba el nuevo guardado por defecto. Resultado: principal nuevo válido + `.bak` antiguo corrupto hasta el siguiente autoguardado exitoso. Si el proceso caía antes de ese siguiente guardado y el principal se dañaba, la restauración intentaría usar un `.bak` corrupto.
- **Riesgo:** ventana real de pérdida de la partida recién recuperada (save bueno en principal, respaldo inutilizable).
- **Fix mínimo:** al detectar principal inválido durante `TryUpdateBackup()`, se registra warning y se llama `QuarantineInvalidBackup(backupPath)`. El helper solo actúa si el respaldo es legible pero inválido según `ReadSave()`; si no existe ya una copia forense (`*.corrupt-*`) intenta preservarla con `TryPreserveCorruptSave()` y solo borra el `.bak` corrupto si la preservación tuvo éxito. No borra respaldos válidos ni ante errores de lectura transitorios.

### 3) Revisado, sin bug confirmado: punto de inyección de ruta
- `SetSaveFilePathForTests`, `PersistentDataPathProviderForTests`, `EnsureDirectoryForTests` y `ForceIgnoreBatchModeForTests` son hooks estáticos nombrados “ForTests” y usados solo por pruebas/herramientas editor (grep). `ResolveSaveFilePath()` prioriza `saveFilePathOverride` solo si está seteado; por defecto sigue usando `persistentDataPath` (o aislamiento batchmode). No hay activación fuera de pruebas en código de runtime.

### 4) Revisado, sin bug confirmado: reintentos/bloqueo
- `TryEnsurePersistentDirectory()` reintenta 2 veces como máximo. `CanReplacePrimary()` reintenta una sola preservación por intento de guardado. No hay bucles sin límite. El I/O es síncrono en hilo principal, igual que el resto de `SaveManager` (no introducido por este cambio).

### 5) Revisado, sin bug confirmado: pérdida del save bueno al reemplazar
- `CanReplacePrimary()` bloquea `PersistMigratedData()` y `SaveGame()` mientras la copia forense del principal rechazado esté pendiente. `TryUpdateBackup()` valida el principal antes de rotarlo y no sobrescribe el `.bak` con contenido inválido. `CommitTempSave()` publica por `File.Replace` o por movimiento con restauración del `.old`. Los catches evitan excepciones no controladas en rutas de Android/IO (`IOException/UnauthorizedAccessException` caen en `Exception`).

### 6) Revisado, sin bug confirmado: pruebas tocando `persistentDataPath` real
- `RecuperacionGuardadoEditModeTests.cs` aísla en `Path.GetTempPath()/vdc_test_<guid>`, fija `SaveManager.SetSaveFilePathForTests(path)`, desactiva flags de sesión en memoria (`VDC.FirstSession.Memory` / `VDC.Service.Memory`) y limpia en `TearDown` (DestroyImmediate, clear path, restaura SessionState, borra directorio temporal). No usa `persistentDataPath` real.

## Archivos cambiados por esta revisión
- `Assets/_Projet/Scripts/Save/SaveManager.cs` — limpieza de `.bak.tmp` y cuarentena segura de `.bak` inválido cuando el principal en disco ya no es validable.
- `Reports/L4_12/AGY/REV_RECUPERACION_GUARDADO.md` — este informe.

## No hecho (por restricción/alcance)
- No se ejecutaron tests EditMode/Unity.
- No se modificó `SaveData.cs` ni fórmulas de gameplay.
- No se tocaron escenas/arte ni se hicieron acciones git.