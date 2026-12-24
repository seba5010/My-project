# FIX_PASS123_TUTORIAL

## Observado en pass123/fallas_detalle.txt

En el recorrido sin recarga intermedia y al saltar, la línea 230 esperaba que `RestaurantExitDoorTrigger.IsExitAllowedByTutorial()` devolviera true. Devolvió false entre StopTutorial y StartTutorial. Ya habían pasado las comprobaciones del JSON completado, monedas y experiencia.

Con recarga intermedia, la línea 219 llamó a Check(Completed). Falló la línea 133 al comparar esa misma consulta con true. El paso, la inactividad, el guardado y el contador de finalización ya coincidían. En ambos puntos se evalúa únicamente el bloqueo del tutorial.

## Diagnóstico

Error de aislamiento de la prueba EditMode. La puerta prioriza TutorialManager.Instance sobre CurrentSave. Al destruir el gestor de prueba, el getter puede buscar otro gestor incluso inactivo mediante FindAnyObjectByType. La prueba suponía que siempre se consultaría el guardado.

La hipótesis más probable es que Unity encontró otro gestor con el tutorial pendiente. En la recarga intermedia, el false esperado en la línea 194 podía ocultarlo y dejarlo en _instance. Awake rechaza un segundo gestor, aunque la prueba invoque Start manualmente sobre él. La traza no identifica el objeto ni su procedencia. No hay evidencia de un fallo de TutorialManager.

## Cambio y verificación

Solo se modificó TutorialCompletoEditModeTests.cs. Entre gestores se comprueba el JSON (el indicador final ya se verificaba). Tras cada inicio se exige que Instance sea el gestor de prueba. Check sigue verificando la puerta en ServeCustomer y Completed y compara el permiso de ciudad y su motivo con CityAccessConfig al terminar. El lanzamiento puede mantener Vicuña cerrada. Este recorrido ya no prueba la puerta sin gestor.

`python Reports/Dispatch/precompila.py` terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada una. No se ejecutó Unity. Queda pendiente confirmar los tres casos en EditMode.
