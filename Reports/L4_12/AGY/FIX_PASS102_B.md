# FIX_PASS102_B · Álbum

En `pass102/editmode.xml`, los casos `CaptureConfirmModal` y `PostalDetailModal` tienen el mismo mensaje y la misma pila completa.

```text
  Expected: True
  But was:  False
at VillaDelChef.EditorTests.FixPendientesUiEditModeTests.BackClosesModalThenAlbumOncePerFrame (System.String modal) [0x000d3] in D:\escritorio\juego creado\My project\Assets\_Projet\Scripts\Core\Editor\FixPendientesUiEditModeTests.cs:107
```

La línea 107 exigía que Transform.Find dejara de encontrar el hijo inmediatamente. AlbumUI.CloseModal primero desactiva el objeto, luego usa Destroy si Application.isPlaying o DestroyImmediate en caso contrario y libera activeModal. Find también encuentra hijos inactivos. El XML no registra el valor de isPlaying ni si Escape se consumió. La destrucción diferida es compatible con el fallo. Además, tests.log (89977–89982 y 90143–90148) confirma que AddComponent ejecutó Awake antes de asignar postalItemPrefab y provocó un LogError en ambos casos.

Modifiqué únicamente la prueba del álbum en FixPendientesUiEditModeTests.cs. Ahora prepara el host inactivo como AlbumUI.EnsureInstance, comprueba que el modal estaba visible y exige que el primer Atrás se consuma, desactive o destruya el modal y mantenga el álbum abierto. Repite Atrás sin reiniciar el router y después simula otro frame con ResetForTests. Comprueba que el álbum se cierre y que pausa no reciba esa pulsación. Si una prioridad superior bloquea el primer consumo, la prueba sigue fallando. No encontré evidencia suficiente para cambiar AlbumUI o EscapeRouter.

## Revisión estática de ServicioCompletoEditModeTests

La suite no figura en ese XML. No encontré una dependencia directa de frameCount. Registra la estación manualmente, reinicia nextPrepTime, avanza los iteradores y llama a Awake y OnEnable del cliente. El riesgo es que Create añade componentes activos antes de que Bind guarde los singleton previos. Si Awake corre en AddComponent, puede sustituir la referencia que se pretendía restaurar. Además, llamar otra vez a OnEnable duplica la suscripción a WorkerManager.OnWorkersChanged. Dejé esta suite sin cambios.

## Validación

`python Reports/Dispatch/precompila.py` terminó con código 0.

```text
Assembly-CSharp: 0 errores (5 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (56 archivos nuevos)
Jugador-PC: 0 errores (5 archivos nuevos)
Jugador-Android: 0 errores (5 archivos nuevos)
```

git diff --check del archivo C# pasó. No ejecuté Unity. Queda pendiente confirmar ambos casos en el próximo pase.
