# CIERRE_SIN_CLIENTES_ATASCADOS

Seguimiento de OBS-4 de AUDIT_JORNADA.md.

## Comportamiento

- RestaurantOperatingManager acumula tiempo únicamente en Closing con clientes activos y sin restauración en curso. El plazo serializado es de 20 minutos según realSecondsPerGameMinute, unos 16,7 segundos de simulación con la configuración predeterminada. Usa Time.deltaTime y respeta la pausa. Reabrir reinicia ambos plazos. Repetir el cierre conserva el avance.
- Al vencer el plazo se liberan las reservas de los ayudantes. CustomerController trata Eating como comida servida y completa el cobro habitual junto con Paying. TryBeginPayment protege los pagos ya registrados. Los clientes en espera salen sin ejecutar la rama de impaciencia, sin cobro y sin aplicar una penalización de cierre.
- OrderBoardService retira las comandas de la sesión por el mismo procedimiento que al salir. Las cancelaciones siguen figurando como tales en el resumen. Se comparten la liberación de asiento, el aviso al grupo y la limpieza de mesa con la salida ordinaria. Las mesas usadas quedan sucias para limpieza.
- Se conserva el recorrido a la puerta con rutas alternativas y detección de atasco. Quienes ya caminan hacia la salida mantienen su ruta. Tras otros 15 segundos de simulación configurables, los restantes emiten CustomerLeft y vuelven al pool por el flujo individual de despawn. La lista se recorre sobre una copia porque los eventos eliminan clientes.
- CompleteCloseIfEmpty conserva las guardas de restauración y persistencia. No se cambiaron SaveData.cs, las fórmulas de pago o reputación ni la paciencia x0.6.

## Verificación

CierreClientesAtascadosEditModeTests.cs incluye cinco casos contando las dos variantes parametrizadas. Cubren la espera sin coste ni pérdida de reputación, la reserva de entrega, el tablero, mesa y silla, el retorno al pool y Closed, el cobro desde Eating y Paying, la despedida ya pagada y la reapertura. El cliente deshabilitado en un GameObject activo simula la falta de avance sin ejecutar navegación.

Se revisaron por búsqueda las pruebas existentes de cierre, incluidas FinDeDiaFix2EditModeTests, FinDeDiaRegressionEditModeTests, QaCierreDiaEditModeTests y AyudanteTareasEditModeTests. Se mantuvieron sus métodos de entrada y las guardas de restauración.

| python Reports/Dispatch/precompila.py | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

La verificación fue estática y de compilación. Por instrucción del usuario no se ejecutó Unity, por lo que queda sin verificar la ejecución de EditMode y el recorrido en escena.
