# FIX_PASS101_B

El XML del pase 100 registra éxito. En el pase 101, Appliance_PausedTickAndReload_UseRemainingSecondsOnce obtuvo 0 en lugar de 7,5 en la línea 589.

El diff de ApplianceWorkstation.Restore muestra que una operación de ingrediente sin salida válida o con cantidad no positiva se rechaza antes de calcular elapsed. La prueba omitía la salida y la cantidad. CookingStation no interviene en esta ruta.

Solo cambié los datos en DespachoPersistenciaEditModeTests.cs. El microondas descongela una unidad de ing_papa_congelada en ing_potato, según thawedVariant. Se conservan la validación y todas las aserciones. De 10,5 s restantes se descuentan 3 s de ausencia una vez. Quedan 7,5 de 15 s. La pausa conserva el progreso, un segundo activo deja 6,5 s y la recarga de la captura en memoria debe mantener 8,5 s transcurridos.

precompila.py dio 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. Sin ejecutar Unity. Queda pendiente confirmar el resultado en EditMode.
