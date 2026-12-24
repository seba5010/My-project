# REV_SAVEMANAGER_SEGUNDO_PLANO

24 de diciembre de 2026 · Villa del Chef

Revisé el diff de `Assets/_Projet/Scripts/Save/SaveManager.cs` frente a HEAD, los informes QA_SEGUNDO_PLANO y FIX_PASS128_AGY, los consumidores y las pruebas. El diff inicial ya incluía cambios ajenos a esta revisión, entre ellos guardado diferido, copias forenses y enrutamiento de escenas. La reversión de FinishSession descrita en PASS128 coincidía con HEAD.

## Hallazgos

1. **Duplicación por pausa, foco y cierre descartada para el mismo estado limpio.** Con Application.isPlaying verdadero y fuera de batch, ambos órdenes de pausa y pérdida de foco mantienen Suspended en Core/RuntimeLifecycle.cs. SaveGame registra el JSON publicado, limpia isSaveDirty y llama a RecordSave. AppInterruption.SaveOnce omite el siguiente evento si continúa suspendido o coincide el frame y MatchesLastSave confirma igualdad. SaveBeforeQuit marca pausa y FinishSession vuelve a usar el mismo control. OnDestroy no escribe. Un fallo permite reintentar. Un cambio directo del JSON, MarkDirty o una nueva interrupción tras reanudar en otro frame pueden justificar otra escritura. Si Android termina el proceso sin aviso final, solo cuenta el último guardado exitoso.

2. **Creación de partida vacía por CurrentSave descartada.** El getter base devuelve exclusivamente currentSaveData. No carga, crea ni modifica nada. No encontré subclases de producción en Assets/_Projet. SaveLifecycleSnapshot retorna ante null o hasStartedGame falso. SaveOnce retorna antes de comparar o escribir durante LoadingSession (carga, transición, entrada desde prólogo o restauración de comensales). El mock de SegundoPlanoEditModeTests sí usa otro campo. Conservé la propiedad virtual.

3. **Bloqueo de Play Mode interactivo descartado.** El cortocircuito de Application.isPlaying evita consultar el aislamiento en pausa, foco y cierre. Batch conserva su tratamiento independiente. Las sesiones especiales de editor InMemoryFirstSession simulan éxito sin disco por diseño.

4. **Riesgo de escritura real en EditMode confirmado y corregido.** FinishSession(false) omitía el aislamiento. Además, ForceIgnoreBatchModeForTests por sí solo habilitaba el directorio real y una ruta de instancia real prevalecía en SaveGame sobre un override temporal. Ahora se comprueba y fija la ruta efectiva normalizada antes de autorizar la escritura en EditMode. El cierre respeta su parámetro batchMode y admite la ruta temporal inyectada por SaveMigrationEditModeTests.Quit_KeepsManagerAvailableDuringFinalSync. La comparación de rutas no resuelve alias por enlaces simbólicos.

5. **Ventana sin destino confirmada y corregida.** CommitTempSave movía el destino a .old antes de publicar el temporal si fallaba File.Replace. Una terminación entre movimientos dejaba ausente el principal o el respaldo. Se conserva File.Move para creación y File.Replace para sustitución. Ante IOException o NotSupportedException en Android se intenta rename de libc en el mismo directorio. En PC se propaga el fallo al manejador existente sin retirar el destino mediante dos movimientos. Esto implica que en un sistema de archivos de PC sin soporte para Replace la actualización falla. El cambio también aplica a migraciones que usan el mismo método.

   SaveGame valida el .tmp por deserialización antes de TryUpdateBackup. El respaldo anterior se rota por .bak.tmp cuando corresponde, salvo casos como restauración desde backup o ausencia de principal. La publicación es por archivo. La pareja no forma una transacción conjunta, un error de respaldo puede permitir publicar el principal y no se garantiza durabilidad frente a pérdida de energía.

## Verificación

Amplié SegundoPlanoEditModeTests con cierre tras pausa y foco, ruta real de instancia con override temporal y omisión de batch sin aislamiento. Las pruebas existentes de RevGuardadoCodexEditModeTests cubren el orden inverso, cambio directo, reintento y SaveBeforeQuit.

`git diff --check` sin errores en ambos archivos C#. `python Reports/Dispatch/precompila.py` terminó con código 0.

| Configuración | Errores |
|---|---:|
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

Por instrucción del solicitante no ejecuté Unity. La evidencia es de código y compilación. Quedan sin ejecutar NUnit, Play Mode y los jugadores reales, incluido el enlace nativo de libc. Para la validación en dispositivo, usar una partida aislada iniciada, comprobar una publicación sin cambios en ambos órdenes de callbacks y cierre, comparar .bak con el principal previo y forzar el fallo de Replace para verificar el destino después del reintento en Android o del error en PC.
