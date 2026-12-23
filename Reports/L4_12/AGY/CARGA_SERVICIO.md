# CARGA_SERVICIO · 2026-12-19

**Diagnóstico**. Hay un fallo reproducible de navegación en el juego y un fallo independiente al desactivar al chef. La ruta por el muro es la explicación más probable de Esc5. El log anterior no registró la celda del bloqueo ni la mesa elegida. Falta confirmar esa ejecución en PlayMode con el Director.

## Cómo se acotó el fallo

Las rutas de código de este informe son relativas a `Assets/_Projet/Scripts/`.

1. `Save/SaveData.cs:87-96,341-342,550-551` separa comensales en espera y servicio de mesa. `Save/SaveManager.cs:889-890,967-978,993` normaliza y captura mobiliario, mostrador, mesas, clientes y platos transportados. `Building/BuildManager.cs:1421-1464` reconstruye los muebles, vincula las sillas y restaura la vajilla mediante `Restaurant/Table.cs:1656-1731,1769-1791`. `Restaurant/DeliveryCounter.cs:184-213` restaura el plato y su estado térmico.
2. `Managers/CustomerManager.cs:133-161` espera la grilla de muebles y resuelve mesa, silla, cliente y receta. `Customers/CustomerController.cs:1419-1459` captura y reanuda la espera, registra la comanda en `Restaurant/Table.cs:846` y arranca la rutina de comer y pagar.
3. `Reports/L4_12/servicio3_out.txt:172-178` confirma la solicitud aceptada y después muestra el plato todavía unido al chef. `Reports/L4_12/LANZ/servicio_e2e_unity.log:3689` identifica las papas fritas. En `Cooking/KitchenActor.cs:212-278` la solicitud exige cliente en espera, mesa y receta coincidentes, y plato disponible. Antes de retirarlo se revalida la reserva. El intento llegó al segundo tramo. El log carece de los avisos de rechazo de `CustomerController.cs:2278-2302`. Si el chef no llega a la mesa en el plazo por celda, conserva el plato y libera la tarea sin llamar a `ReceiveDish` (`KitchenActor.cs:280-286,604`).
4. En `Assets/_Projet/Scenes/02_Restaurant.unity:8632-8697,15036,16820-16885,27830-27881` hay dos muros sólidos en la fila 6 y una puerta trigger en (13,6). La escena carece del componente opcional `KitchenPartitionGridSync`. La grilla solo registraba los muros exteriores. El buscador podía elegir (23,6), cuyo centro (7.5, -5.5) está dentro del muro derecho. Esc3 deja la mesa del grupo sucia. El orden observado en `servicio3_out.txt:49-52` comienza por (11,12) y (19,12). A igual capacidad se elige la primera disponible (`Customers/CustomerPartyController.cs:156-176`). Esto explica por qué el fallo puede aparecer al servir la segunda mesa incluso con una carga correcta.

## Cambios y líneas

| Archivo | Antes | Después |
| --- | --- | --- |
| `Building/GridManager.cs` | 80-92, 173-212 · inicialización con perímetro exterior | 80-81 · registra la separación física en Start, antes de la restauración diferida de muebles |
| `Building/KitchenPartitionGridSync.cs` | 34-59 · solo escaneaba si había componente instalado | 34-75 · comparte la lectura de colliders de la misma escena. Un solo escaneo para muros fijos. Si hay sincronización dinámica activa, conserva su control. La liberación de muebles respeta los obstáculos estáticos en `GridManager.cs:315-318` |
| `Cooking/KitchenActor.cs` | 64-75, 290, 649-663 · cambio de padre directo o indirecto durante OnDisable | 65-103, 317, 677-696 · el mostrador difiere la devolución un frame. El actor suspendido conserva el plato en el guardado. Si se reactiva antes, lo sigue llevando. Sin mostrador queda con el actor. Se evita también la recuperación síncrona del plato transportado durante la desactivación |
| `Managers/WorkerManager.cs` | 104-116 · destruir al despedir podía destruir el plato hijo antes del siguiente frame | 104-123 · cancela la tarea y devuelve el plato de KitchenActor al mostrador disponible antes de destruir al ayudante |
| `Core/Editor/ServicioE2EPlayModeRunner.cs` | 540-566, 800-805 · esperaba otros 20 segundos incluso si la entrega había abortado | 548-575, 810-823 · en ambas cargas comprueba comanda, destinatario, plato y separación de las mesas. Si la entrega termina mal indica mesa, posición del chef, plato y estado. Tras pagar y salir exige una vajilla sucia y un plato menos en el mostrador |
| `Core/Editor/BuildGridAndPassageValidationEditModeTests.cs` | 121 · sin cobertura de la partición física | 121-155 · cuatro mesas, muros, puerta y liberación de ocupaciones |
| `Core/Editor/DespachoPersistenciaEditModeTests.cs` | 197 · sin cobertura de desactivación con plato | 197-239 · dos casos, devolución diferida y reactivación previa, con captura de guardado |

La entrega cambia a Eating antes de terminar la tarea (`CustomerController.cs:2304-2324`). Se mantienen el control de pago único (`1579,1840-1844`), el consumo antes del abono (`1720-1736`, `Table.cs:1361-1404`) y las comprobaciones de receta, venta, propina, delta de monedas y estadísticas del runner (`857-894`). No se modificó la lógica contable ni el formato de guardado.

## Verificación sin Unity

- Ejecuté el código de `Utilities/GridPathfinding.cs` en memoria con sustitutos de vectores y grilla, convirtiendo el getter de fCost a sintaxis clásica para el compilador de PowerShell. Usé las mesas y sillas de `DiningLayoutPlan`, la ocupación de las estaciones y los cuatro accesos del mostrador (19,1), (20,2), (21,2), (22,1). Modelé la fila 6 primero libre y luego bloqueada donde hay muros. Antes, las 8 rutas del este atravesaban (23,6) y las 8 del oeste pasaban por la puerta. Después, **16 de 16** cruzaron únicamente por (13,6). Esta comprobación aísla el algoritmo. No ejecuta Física 2D ni la restauración de Unity.
- Roslyn del SDK .NET 10.0.401, referencias y símbolos de los dos csproj. Juego, 382 fuentes, 0 errores y 49 advertencias. Editor contra la DLL recién compilada, 295 fuentes, 0 errores y 25 advertencias. Ninguna advertencia señala archivos modificados. Respuestas y logs en `Temp/CargaServicio/`.
- **Pendiente del Director**. Ejecutar los seis casos EditMode nuevos y el lote ServicioE2E completo, incluidas las dos cargas de Esc5, Esc6, Esc7 y la salida de PlayMode. No se ejecutó Unity. Se leyó `FIX_AYUDANTE_CAPA.md` y se conservó el cambio concurrente de profundidad de KitchenActor. No se editó WorkerController, PlayerController, PhoneAppsCaptureRunner, escenas, arte, .meta ni .asset.
