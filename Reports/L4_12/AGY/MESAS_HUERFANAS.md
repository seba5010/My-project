# MESAS_HUERFANAS — revisión de REV_SILLAS_CLIENTES §5.B

Referencias relativas a `Assets/_Projet/Scripts/`. El antes corresponde al código leído al iniciar la tarea.

## B5.1 confirmado y corregido

En `Workers/WorkerController.cs:536` el ayudante reserva la toma de comanda. Mientras el indicador siga activo, la selección omite la mesa en `WorkerController.cs:1356,1373`. El ayudante tiene rutas de liberación propias, por lo que el bloqueo puede ser temporal.

| Ruta en Restaurant/Table.cs | Antes | Después |
| --- | --- | --- |
| CancelPartyReservation | Table.cs:780-801 dejaba el indicador activo | Table.cs:780-802 lo libera en Table.cs:790 dentro de la comprobación del grupo |
| CancelCustomerReservation | Table.cs:814-841 omitía el indicador incluso en la salida anticipada | Table.cs:815-842 conserva la retirada del pedido individual, descarta un titular distinto en Table.cs:818 y libera la comanda en Table.cs:819 antes de proteger Dirty y Cleaning |
| MarkDirty | Table.cs:1473-1518 solo liberaba la reserva de limpieza | Table.cs:1473-1519 libera también la comanda en Table.cs:1478 |

## B5.2 confirmado parcialmente y sin cambios en los cinco campos

MarkDirty no reinicia los cinco campos. No se cumple la condición de que todos hayan terminado de comer. Llamadores de producción antes y después, sin cambios:

- `Customers/CustomerController.cs:2458-2484` separa la salida de grupo de la individual. El cliente individual que ya comió marca la mesa en la línea 2477.
- `Customers/CustomerPartyController.cs:202-230` exige que todos hayan terminado o estén saliendo y cancela la reserva antes de ensuciar.
- `Customers/CustomerPartyController.cs:244-265` permite disolver el grupo con al menos un plato servido. Un miembro puede estar comiendo (`CustomerController.cs:1543-1548`) cuando otro agota la paciencia (`CustomerController.cs:1462-1498`). El grupo cancela la reserva en la línea 253 y ensucia en la 254 **antes** de pedir a sus miembros que salgan. No comprueba que hayan terminado. La cancelación ya libera currentParty e isReserved y retira los pedidos del grupo.
- `Building/BuildManager.cs:1421-1436` restaura mobiliario sucio antes de reanudar clientes (`Managers/CustomerManager.cs:139-158`).

Se conservan pendingDinerOrders, currentOrder, tableCoordinatedDish, currentParty e isReserved en MarkDirty. A diferencia de lo indicado en la revisión original, FinishCleaning tampoco asigna currentParty a null (antes Table.cs:1526-1546, después Table.cs:1527-1547).

## B5.3 sin reproducción concreta

Se revisaron `Customers/CustomerController.cs:994,1188,2481` y `UI/ServiceRecoveryPresenter.cs:529`. No se identificó una secuencia que deje una silla huérfana con otro titular vigente. Se mantiene el comportamiento de retirar el pedido del solicitante y proteger la reserva ajena (antes Table.cs:816,827, después Table.cs:817-818).

## Verificación

Archivo nuevo `Core/Editor/MesasHuerfanasEditModeTests.cs`. Casos en líneas 39, 56, 80 y 92 para cancelación individual y grupal con intento ajeno, transición a Dirty y cancelación durante Cleaning. Revisión estática de las ramas y referencias. Unity y la suite EditMode no se ejecutaron por instrucción del usuario.
