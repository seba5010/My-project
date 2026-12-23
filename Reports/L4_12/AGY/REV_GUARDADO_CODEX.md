# REV_GUARDADO_CODEX — Revisión Cruzada de Guardado y Ciclo de Vida

Revisión estática cruzada de los informes [QA_GUARDADO_IDA_VUELTA.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/QA_GUARDADO_IDA_VUELTA.md) y [QA_CICLO_VIDA_ANDROID.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/QA_CICLO_VIDA_ANDROID.md) y del código fuente en `Assets/_Projet/Scripts`.

## Resumen Ejecutivo

No se encontraron bugs claros que requirieran modificar código de producción en los archivos revisados (`SaveManager`, `RuntimeLifecycle`, `PauseMenuUI`, `AudioManager`, `EscapeRouter`, `StoryCampaignUI`, `RecipeManager`, `RecipeMasteryManager`). Todos los flujos críticos consultados mantienen invariantes consistentes.

Se agregó la suite de pruebas EditMode [RevGuardadoCodexEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RevGuardadoCodexEditModeTests.cs) que ejercita las clases reales en memoria o usando un directorio temporal aislado (`SaveManager.SetSaveFilePathForTests`), sin escribir jamás en el guardado real del jugador.

## Hallazgos por Área Revisada

1. **Pausar dos veces con cambios entre medio (`SaveManager` / `AppInterruption`)**
   - [RuntimeLifecycle.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/RuntimeLifecycle.cs#L6-L39): `SetPause(false)` y `SetFocus(true)` limpian `saved = false` en cuanto `!Suspended`. Además, `SaveOnce` ignora la supresión por `saved` o `savedFrame == frame` cuando `dirty == true` (`!dirty && (saved || savedFrame == frame)`).
   - [SaveManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Save/SaveManager.cs#L362-L423): `MarkDirty()` activa `isSaveDirty = true` ante cambios persistentes, por lo que una segunda pausa vuelve a escribir el guardado actualizado.

2. **Cerrar la app tras un guardado fallido (`SaveManager` / `AppInterruption`)**
   - [RuntimeLifecycle.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/RuntimeLifecycle.cs#L37): `SaveOnce` solo invoca `RecordSave(frame)` si `write()` retorna `true`. Si `SaveGame()` falla (retorna `false`), `saved` permanece en `false` y `savedFrame` no se actualiza, permitiendo que `OnApplicationQuit()` -> `FinishSession()` reintente el guardado.

3. **Guardar y salir (`PauseMenuUI` / `SaveManager`)**
   - [PauseMenuUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PauseMenuUI.cs#L922-L982): `SaveAndReturnToMenu()` llama a `SaveGame()` antes de cargar `00_MainMenu`. `QuitGame()` llama a `SaveBeforeQuit()`, que marca `interruption.SetPause(true)` y ejecuta `SaveOnBackground()`; si tiene éxito, `FinishSession()` en `OnApplicationQuit()` evita la doble escritura en disco.

4. **Banderas que puedan quedar pegadas en `true`**
   - [SaveManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Save/SaveManager.cs#L483-L489): `loadingData` se limpia en bloque `finally`.
   - [SaveManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Save/SaveManager.cs#L22-L26): `_applicationQuitting` y `RuntimeLifecycle.quitting` se reinician con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
   - [AudioManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/AudioManager.cs#L123-L136): `OnDestroy()` restablece `backgroundSuspended = false` y `MenuPaused = false` cuando se destruye el singleton activo.

5. **Audio tras pausa (`AudioManager` / `PauseMenuUI`)**
   - [AudioManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/AudioManager.cs#L175-L227): en móvil, `OnApplicationFocus` y `OnApplicationPause` comparten `AppInterruption`, esperando a que ambas señales regresen para llamar `ResumeAudioFromBackground()`. En escritorio `OnApplicationFocus` retorna temprano para no silenciar en Alt+Tab. Si `MenuPaused` sigue activo al volver del segundo plano, `AudioListener.pause` permanece en `true` hasta que `PauseMenuUI.ReleasePause()` restablece `MenuPaused = false` y reanuda música y SFX.

6. **Botón Atrás / Escape (`EscapeRouter` / `PauseMenuUI` / `StoryCampaignUI`)**
   - [EscapeRouter.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/EscapeRouter.cs#L81-L94): `HasHigherPriorityModalOpen(EscapePriority.Pause)` comprueba `QuestUI.Instance.IsOpen()`, `StoryCampaignUI.Instance.IsOpen` y el estado activo de `BuildUI.Instance`.
   - [StoryCampaignUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/StoryCampaignUI.cs#L257-L268) y [PauseMenuUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PauseMenuUI.cs#L169-L215): cuando ningún panel superior está abierto, `PauseMenuUI.ProcessEscapeAndBack()` consume `EscapePriority.Pause` y alterna la pausa.

7. **Maestría de recetas sin conteo doble (`RecipeManager` / `RecipeMasteryManager`)**
   - [RecipeManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/RecipeManager.cs#L250-L270): `RecordProductionBatch` incrementa `completedBatches` y `preparationCount` una sola vez; `RecipeMasteryManager.RecordDishPrepared` ([RecipeMasteryManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs#L369-L372)) es no-op y no duplica contadores.
   - [RecipeMasteryManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs#L414-L446): `PopulateSaveData` consolida filas repetidas por `recipeID` usando `Mathf.Max`, preservando los lotes sin sumarlos.

## Pruebas EditMode Agregadas

Archivo: [RevGuardadoCodexEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/RevGuardadoCodexEditModeTests.cs)

- `SaveManager_PauseTwiceWithChangesBetween_PersistsBoth`
- `SaveManager_FailedBackgroundSave_AllowsRetryOnQuit`
- `SaveManager_SaveBeforeQuit_PreventsDuplicateWriteOnFinishSession`
- `AudioManager_PauseAndResume_RestoresListenerUnlessMenuPaused`
- `EscapeRouter_StoryPanelBlocksPauseUntilClosed_ThenBackOpensAndClosesPause`
- `RecipeMastery_RecordProductionBatch_DoesNotDoubleCount`

## Verificación

- `python Reports/Dispatch/precompila.py`: código de salida `0`.
  - `Assembly-CSharp`: 0 errores
  - `Assembly-CSharp-Editor`: 0 errores
  - `Jugador-PC`: 0 errores
  - `Jugador-Android`: 0 errores
- Unity no fue ejecutado por restricción de la tarea; las pruebas EditMode quedan compiladas y listas para ejecutarse en el runner de Unity.
