# GUARDAR_TRAS_COBRO · Implementación Opción 2 (Hallazgo AGC-01)

- **Referencia**: `Reports/L4_12/AGY/AUDIT_GUARDADO_COBRO.md` (hallazgo **AGC-01**, Opción 2).
- **Restricciones respetadas**:
  - No se ejecutó Unity.
  - No se ejecutaron comandos git (`commit`, `push`, `add`, `reset`, `checkout`, `clean`, `stash`).
  - No se modificó `SaveData`, recompensas, fórmulas de economía ni el intervalo de autoguardado de `60f` s.
  - No se modificaron `AudioManager`, `HelperIntroDialogUI` ni `PrologueController`.
  - No se tocaron escenas, arte ni paquetes.

---

## Cambios realizados

1. **`Assets/_Projet/Scripts/Save/SaveManager.cs`**
   - Se agregó `public virtual void RequestSaveSoon(string motivo)` con antirrebote de `SaveSoonDebounceSeconds = 1.5f` en tiempo no escalado (`Time.unscaledDeltaTime`).
   - Cada llamada válida marca `MarkDirty()`, registra el motivo y reinicia `saveSoonRemainingSeconds = 1.5f`, de modo que múltiples cobros seguidos producen una única escritura a disco 1.5 s después de la última solicitud.
   - `Update()` invoca `protected void TickSaveSoon(float unscaledDeltaTime)` para funcionar incluso cuando el juego está en pausa (`Time.timeScale == 0f`).
   - Respeta exactamente las mismas condiciones de seguridad que el autoguardado: no estar cerrando (`!_applicationQuitting`), `!IsLoadingSession` (propiedad `protected virtual` respaldada por `LoadingSession`), `CurrentSave != null` y `CurrentSave.hasStartedGame`. Al guardar con éxito limpia `isSaveDirty = false`.
   - En `OnDestroy()` se limpia `saveSoonPending` y `saveSoonRemainingSeconds`.

2. **`Assets/_Projet/Scripts/Customers/CustomerController.cs`**
   - Se importó `VillaDelChef.Save`.
   - Justo después de `EconomyManager.Instance.RecordServiceIncome(baseDish, regularTip, musTip, otherBonus, sourceId);` se agregó `SaveManager.Instance?.RequestSaveSoon("cobro_cliente");`.

3. **`Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs`**
   - Justo después del cobro separado de propina musical de peatones (`economyManagerRef.RecordServiceIncome(0, 0, tip, 0, charId);`) se agregó `SaveManager.Instance?.RequestSaveSoon("propina_peaton");`.

4. **`Assets/_Projet/Scripts/Core/Editor/GuardarTrasCobroEditModeTests.cs`**
   - Suite EditMode con `MockSaveManager : SaveManager` (regla R19, sobrescribiendo `CurrentSave`, `SaveData`, `IsLoadingSession`, `MarkDirty` y `SaveGame`) y aislamiento adicional de ruta temporal para nunca escribir el guardado real del jugador.
   - Casos cubiertos:
     - `RequestSaveSoon_MultipleRequestsInRow_DebouncesAndSavesOnceAfterLastRequest`
     - `RequestSaveSoon_DuringPauseTimeScaleZero_SavesUsingUnscaledTime`
     - `RequestSaveSoon_DuringLoadingSession_DoesNotSave`
     - `RequestSaveSoon_WithoutStartedGameOrNullSave_DoesNotSave`

---

## Verificación

- **Precompilación (`python Reports/Dispatch/precompila.py`)**: **0 errores** en las 4 configuraciones:
  - `Assembly-CSharp`: 0 errores (6 archivos nuevos)
  - `Assembly-CSharp-Editor`: 0 errores (104 archivos nuevos)
  - `Jugador-PC`: 0 errores (6 archivos nuevos)
  - `Jugador-Android`: 0 errores (6 archivos nuevos)
- **Unity Test Runner**: No ejecutado (prohibido ejecutar Unity en esta tarea). Las pruebas en `GuardarTrasCobroEditModeTests.cs` quedan listas para validación en EditMode.
