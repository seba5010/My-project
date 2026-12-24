# FIX_PASS130_GUARDADO — Aislamiento de pruebas de guardado (pasadas 129/130)

**Fecha:** 2026-12-24  
**Archivos modificados:**
- `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaPrimerArranqueEditModeTests.cs`

---

## 1. Verificación del diagnóstico

Se revisaron `Reports/L4_12/pass130/fallas_detalle.txt`, los informes de pass 128/segundo plano y el código vigente de `SaveManager.cs`, `QaTransicionesEditModeTests.cs` y `QaPrimerArranqueEditModeTests.cs`.

**La hipótesis de que la nueva condición de edición de `SaveManager` bloqueaba estas dos pruebas resultó ser un falso positivo:**

- `QaTransicionesEditModeTests.PauseMenuUI_SaveAndReturnToMenu...` invoca `PauseMenuUI.SaveAndReturnToMenu` → `SaveManager.SaveGame()` directamente. No pasa por `ShouldSkipBackgroundOrEditModeSave()`, `OnApplicationPause`, `SaveOnBackground()` ni `FinishSession()`.
- `QaPrimerArranqueEditModeTests.SaveCorruptoOVacio...` llama `LoadOrCreateData()` y luego `CanContinueGame()`. Tampoco pasa por el guard de segundo plano/cierre.
- Ambas pruebas ya declaran su ruta temporal aislada con `SaveManager.SetSaveFilePathForTests(tempSavePath)` en su `SetUp`, y `HasIsolatedSaveForTests()` / el guard de `SaveGame()` aceptan correctamente esa ruta temporal.

**Causa real verificada en `Reports/L4_12/pass130/editmode.xml` y en el código:**

1. En la pasada 130, la suite `TutorialUiEditModeTests` (que corre antes de `QaTransicionesEditModeTests` y `QaPrimerArranqueEditModeTests`) falla completa en su `TearDown` con `ArgumentException: Set Method not found for 'Instance'`.
2. `TutorialUiEditModeTests.TearDown()` (línea 99) llama `SetStatic(typeof(TutorialUI), "Instance", previousTutorialUI)`. `TutorialUI.Instance` es una propiedad de solo lectura, por lo que `PropertyInfo.SetValue` lanza excepción. La ejecución de `TearDown` se aborta antes de llegar a la línea 107:
   `SessionState.SetBool("VDC.FirstSession.Memory", previousMemoryMode);`
3. Como resultado, queda filtrada la bandera `VDC.FirstSession.Memory = true` para el resto de la corrida EditMode. Con esa bandera activa, `SaveManager.InMemoryFirstSession` devuelve `true`:
   - En `SaveGame()`, la rama `if (InMemoryFirstSession)` (línea 1393) simula éxito sin escribir en disco → `tempSavePath` no se crea y falla la línea 237 de `QaTransicionesEditModeTests`.
   - En `LoadOrCreateDataCore()`, la rama `if (InMemoryFirstSession)` (línea 635) no lee el archivo temporal; conserva el `SaveData` por defecto con `hasStartedGame = false` → `CanContinueGame()` devuelve `false` y falla la línea 287 de `QaPrimerArranqueEditModeTests`.

---

## 2. Corrección aplicada (lado correcto y mínimo)

Se corrigieron las dos pruebas para que declaren explícitamente su aislamiento también frente a banderas de sesión en memoria filtradas por otras suites, siguiendo el patrón ya usado por `RecuperacionGuardadoEditModeTests`:

- En el `SetUp` de ambas pruebas:
  - Se guarda el estado previo de `UnityEditor.SessionState` en `"VDC.FirstSession.Memory"` y `"VDC.Service.Memory"`.
  - Se fijan ambas claves en `false` antes de crear/configurar `SaveManager` y la ruta temporal.
- En el `TearDown` de ambas pruebas:
  - Se restauran los valores previos de ambas claves.

No se modificó `SaveManager.cs`: la protección de EditMode vigente sigue intacta y continúa impidiendo escribir el guardado real del jugador sin aislamiento; las pruebas siguen usando la ruta temporal oficial (`SetSaveFilePathForTests`) y ahora también limpian el estado de sesión heredado.

---

## 3. Pendiente documentado (fuera de los archivos asignados)

- `Assets/_Projet/Scripts/Core/Editor/TutorialUiEditModeTests.cs` línea 99: `TearDown` intenta asignar la propiedad de solo lectura `TutorialUI.Instance` por reflexión, abortando el `TearDown` antes de restaurar `VDC.FirstSession.Memory` y las preferencias. Debe corregirse allí el helper/orden de limpieza (por ejemplo, no intentar escribir propiedades sin setter) para eliminar la fuga en origen. No se editó por no estar en los archivos permitidos de esta tarea.
- Otros `TearDown` que guardan `SaveManager.InMemoryFirstSession` (bool combinado) y lo reescriben en `"VDC.FirstSession.Memory"` pueden perpetuar el estado de `"VDC.Service.Memory"`; conviene revisar ese patrón si vuelve a aparecer contaminación entre suites.

---

## 4. Verificación

- Revisión manual de los cambios en ambos archivos de prueba.
- `python Reports/Dispatch/precompila.py`: **no ejecutado** porque el entorno de este agente no expone herramienta de terminal/shell. Queda pendiente de ejecución por el orquestador.
- Unity no fue ejecutado por restricción expresa.
