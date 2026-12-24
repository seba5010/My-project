# REV_GUARDAR_TRAS_COBRO · Revisión AGC-01 (RequestSaveSoon)

- **Revisado**: `Reports/L4_12/AGY/GUARDAR_TRAS_COBRO.md` y cambios asociados.
- **Archivos revisados**: `Assets/_Projet/Scripts/Save/SaveManager.cs`, `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Core/Editor/GuardarTrasCobroEditModeTests.cs` (también se verificó la llamada extra en `Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs:544`, solo lectura; no editada por estar fuera de la tarea).
- **Restricciones respetadas**: no se ejecutó Unity; no se usaron comandos git; no se tocó `SaveData` ni fórmulas de precios/tiempos; no se tocaron arte/escenas/QuestSO; cambios mínimos.

## Verificaciones

1. **Antirrebote con `Time.timeScale == 0` (pausa)**: OK. `SaveManager.Update()` llama `TickSaveSoon(Time.unscaledDeltaTime)` (`SaveManager.cs:370-372`) y el contador descuenta `unscaledDeltaTime` (`SaveManager.cs:~388-392` en la versión corregida). La prueba `RequestSaveSoon_DuringPauseTimeScaleZero_SavesUsingUnscaledTime` cubre este caso. No se cambió el autoguardado existente (`WaitForSeconds` escalado, comportamiento previo).

2. **Solicitud durante `LoadingSession` no se pierde (bug real, corregido)**: **BUG REAL**.
   - **Antes**: `RequestSaveSoon` retornaba temprano si `IsLoadingSession` era true (`if (IsLoadingSession || save == null || !save.hasStartedGame) return;`) y no marcaba dirty ni programaba nada, perdiendo la solicitud. Además, si había una solicitud pendiente y `TickSaveSoon` se ejecutaba durante carga, limpiaba `saveSoonPending` y retornaba sin guardar ni reprogramar, perdiendo también ese caso.
   - **Impacto**: un cobro/evento crítico que llegara en ventana de carga/transición podía quedar sin persistir hasta un cambio posterior que marcara dirty; el reporte pedía explícitamente "deberia guardarse al terminar la carga o en el siguiente autoguardado".
   - **Corrección mínima** (`SaveManager.cs`):
     - `RequestSaveSoon`: siempre marca `MarkDirty()` y registra la solicitud pendiente cuando hay save válida iniciada; ya no descarta por `LoadingSession`.
     - `TickSaveSoon`: si `IsLoadingSession` es true, **difiere** (return sin limpiar pending ni descontar tiempo). Al terminar la carga, el siguiente tick descuenta el antirrebote y guarda. También evita guardado redundante si `isSaveDirty` ya fue limpiado por otro flujo (`if (!isSaveDirty) return;`).
   - **Pruebas**: se actualizó `RequestSaveSoon_DuringLoadingSession_DoesNotSave` para exigir que se marque dirty durante carga (sin guardar en ese momento) y se agregó `RequestSaveSoon_PendingRequestDuringLoading_DefersAndSavesAfterLoadEnds` para cubrir el caso de solicitud pendiente que cruza una carga y se persiste al finalizar.

3. **No doble guardado simultáneo con autoguardado de 60 s ni con `OnApplicationPause`**: OK con matiz.
   - No hay simultaneidad real: Unity ejecuta `Update`/corrutinas en hilo principal.
   - **Autoguardado 60 s**: el loop (`AutosaveLoop`) guarda solo si `isSaveDirty && !LoadingSession && currentSaveData != null && currentSaveData.hasStartedGame` y limpia `isSaveDirty` al éxito. `TickSaveSoon` ahora también salta si `!isSaveDirty`, evitando guardado redundante cuando el autoguardado ya persistió.
   - **`OnApplicationPause`/foco**: `SaveLifecycleSnapshot()` usa `AppInterruption.SaveOnce(...)` con dedupe por frame/snapshot y no limpia `isSaveDirty`; podría existir un guardado redundante posterior por `TickSaveSoon` (no simultáneo). No lo cambié por ser comportamiento preexistente del flujo de pausa y para mantener el cambio mínimo; el riesgo es solo I/O extra idempotente, no corrupción.

4. **Destrucción del `SaveManager` no deja corrutina colgando**: OK. `RequestSaveSoon` no crea corrutinas; usa estado + `Update()/TickSaveSoon`. `OnDestroy()` detiene `autosaveCoroutine` (`StopCoroutine` + null) y limpia `saveSoonPending/saveSoonRemainingSeconds` (`SaveManager.cs:280-297`). No hay corrutina del mecanismo save-soon.

5. **Las pruebas no escriben el guardado real**: OK. `GuardarTrasCobroEditModeTests.cs` usa `MockSaveManager : SaveManager` (R19) que sobreescribe `SaveGame()` para solo contar llamadas (sin I/O real), aísla ruta con `SaveManager.SetSaveFilePathForTests(tempSavePath)` a carpeta temporal y limpia en `TearDown`. Además verifica `Assert.IsFalse(File.Exists(tempSavePath), ...)` en el caso de debounce.

## Otros hallazgos (sin cambio por alcance)

- `Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs:544` también llama `SaveManager.Instance?.RequestSaveSoon("propina_peaton");` (mismo patrón). No presenta bug por firma/uso; se beneficia de la corrección en `SaveManager`. No lo modifiqué porque no estaba listado para edición.
- `SaveManager` ya expone `IsLoadingSession` como `protected virtual` (R19-friendly) y el mock lo sobreescribe correctamente.

## Precompilación

- **No ejecutada en este entorno**: no hay herramienta de shell/comando disponible en esta sesión (el subagente `general` también reportó ausencia de shell; exit code 127, comando no corrido). El task pidió `python Reports/Dispatch/precompila.py`; queda **pendiente de ejecutar por Claude/usuario**.
- **Verificación estática realizada**: cambios limitados a firmas existentes (`RequestSaveSoon` misma firma), campos ya existentes (`isSaveDirty`, `saveSoonPending`, `saveSoonRemainingSeconds`), métodos existentes/visibles (`MarkDirty`, `SaveGame`, `TickSaveSoon`, `IsLoadingSession`, `CurrentSave`); pruebas EditMode dentro de `#if UNITY_EDITOR` y namespace coherente.

## Resultado

- **Conclusión**: había 1 bug real (pérdida de solicitud de guardado durante `LoadingSession` / descarte al vencer timer en carga). Corregido con cambio mínimo en `SaveManager` + ajuste/agregado de prueba EditMode. No se tocaron `SaveData`, economía, escenas ni arte.
