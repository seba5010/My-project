# Mostrador de entrega · pasada 59

**Ambos casos deberían pasar con el ajuste.** Verificación estática y compilación con Roslyn. No se ejecutó Unity.

En `pass59/editmode.xml`, ambos fallos apuntan a la antigua línea 58. El IL previo al ajuste sitúa `original == null` en `0x00d4`. El log de la pasada muestra que la prueba quedó entre dos casos de la misma clase (líneas 71572 y 71623), después de cargar `00_Boot` y ejecutar `SaveManager.Awake` (71431–71444) y antes de restaurar la escena del editor (71674). Es consistente con PlayMode y destrucción diferida. No se puede atribuir el fallo solo a una compilación intermedia.

1. En EditMode puro, el test llama directamente a ambas restauraciones. No necesita `Awake`, `Start`, la corrutina de inicio, `GridManager` ni los singleton de construcción y despacho. Un `SaveManagerMock` inactivo recibe `MarkDirty` sin cargar archivos. Al terminar se restituye la instancia previa.
2. El original transfiere el plato transportado a la cola y vacía la lista de transporte. Quedan 1 y 2 platos respectivamente. El catálogo resuelve `counter_delivery` y el original es movible. En edición se exige `DestroyImmediate`. En PlayMode, si aún existe, debe estar desactivado.
3. Se exige un único reemplazo activo, distinto y con ID `dispatch`. Su `Setup` crea tres posiciones y `BuildManager` restaura la cola en la misma llamada. La repetición queda bloqueada por `restoredFromSave`. Con el ciclo de vida normal, el primer plato ocupa la primera posición y los órdenes de dibujo son 7, 8, 9 y 10.
4. Al guardar se exigen 1 y 2 entradas, con una sola marca de maestría y el plato transportado al final en los índices 0 y 1. Solo se modificó la prueba.

Roslyn .NET SDK 10.0.401 con referencias y analizadores Bee. **0 errores** en juego y editor. Una advertencia ajena UAC1015 en `SaveData_CharacterAffinity.cs:19`. Registros en `scratch/CheckCounterTest_20261220_210000/`.
