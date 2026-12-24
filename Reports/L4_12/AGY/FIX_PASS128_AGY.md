# FIX_PASS128_AGY — Corrección de SaveManager tras pasada 128

**Fecha:** 2026-12-24  
**Archivo modificado:** `Assets/_Projet/Scripts/Save/SaveManager.cs`

---

## 1. Diagnóstico de las fallas (Pasada 128)

1. **`SaveMigrationEditModeTests.Quit_KeepsManagerAvailableDuringFinalSync` (`Expected: True, But was: False`)**
   - `SaveMigrationEditModeTests.CreateManager()` aísla el guardado asignando por reflexión el campo de instancia `saveFilePath` a una ruta temporal en `Path.GetTempPath()`, sin usar `saveFilePathOverride`, `PersistentDataPathProviderForTests` ni `ForceIgnoreBatchModeForTests`.
   - Al invocar `FinishSession(false)` en EditMode, el guard `skipEditModeWithoutTestIsolation` bloqueaba `SaveLifecycleSnapshot()`, impidiendo que se ejecutara `SaveGame()` y que se disparara `OnSaveGame`.

2. **`SegundoPlanoEditModeTests.SaveManager_PauseAndFocusLost_SavesOnce` (`Expected: 1, But was: 0`)**
   - `MockSaveManager` (subclase de prueba) sobreescribe `public override SaveData CurrentSave` respaldado en su propio campo privado `data`, sin escribir en el campo privado `currentSaveData` de la clase base `SaveManager`.
   - `SaveLifecycleSnapshot()` y `MatchesLastSave()` leían directamente `currentSaveData` en lugar de la propiedad virtual `CurrentSave`, por lo que `currentSaveData` era `null` en `MockSaveManager` y `SaveLifecycleSnapshot()` retornaba antes de invocar `interruption.SaveOnce(...)`.

---

## 2. Cambios Realizados en `SaveManager.cs`

1. **`FinishSession(bool batchMode)`**
   - Se revirtió el bloqueo de EditMode en `FinishSession` para restaurar `if (!batchMode && !_applicationQuitting) SaveLifecycleSnapshot();`, preservando intacta la prueba `SaveMigrationEditModeTests.Quit_KeepsManagerAvailableDuringFinalSync` y el contrato de `SaveManagerLifecycleEditModeTests.FinishSession_BatchModeDoesNotWrite`.
2. **`ShouldSkipBackgroundOrEditModeSave()` y `HasIsolatedSaveForTests()`**
   - Se convirtió `ShouldSkipBackgroundOrEditModeSave()` en método de instancia y se delegó la comprobación de aislamiento a `HasIsolatedSaveForTests()`, que además de `saveFilePathOverride`, `PersistentDataPathProviderForTests` y `ForceIgnoreBatchModeForTests` reconoce cuando el campo `saveFilePath` ya apunta a una ruta distinta del guardado real en `Application.persistentDataPath`.
   - Mantiene protegida la escritura al archivo real del jugador en EditMode (y preserva el paso de `SaveManager_PauseInEditModeWithoutTestIsolation_DoesNotSave`, donde `saveFilePath` es `null` y los flags de prueba están desactivados).
3. **`SaveLifecycleSnapshot()` y `MatchesLastSave()`**
   - Se reemplazó el acceso directo al campo `currentSaveData` por la propiedad virtual `CurrentSave` para respetar mocks/subclases que sobreescriben `CurrentSave`.

---

## 3. Verificación

Comando ejecutado después de la edición final:
```bash
python Reports/Dispatch/precompila.py
```
Resultado observado (exit code `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (153 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`

*(Unity no fue ejecutado por restricción explícita de la tarea.)*
