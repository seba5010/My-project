# PRUEBA_SERVICIO_COMPLETO

Se agregó `Assets/_Projet/Scripts/Core/Editor/ServicioCompletoEditModeTests.cs`. La clase `VillaDelChef.EditorTests.ServicioCompletoEditModeTests` contiene dos métodos y tres casos NUnit.

## Cobertura

- El restaurante abre mediante `OpenRestaurant`. Un cliente individual reserva una mesa `table_wood` con dos sillas vinculadas, se sienta y elige `rec_fries` en un menú de una receta. Se verifica la burbuja, la toma manual y el rechazo de una segunda confirmación.
- La freidora recibe dos porciones de ingredientes. El test comprueba el inventario antes de confirmar, tras intentar confirmar dos veces y al terminar. Avanza con `AdvanceSuspendedTime`, reserva el cupo, retira el plato una vez, lo deposita en el mostrador y lo entrega mediante `ReceiveDish`.
- El cliente come y paga. Se exige un único cambio de saldo, un único evento de servicio exitoso y el rechazo de otro intento de pago. Con precio 135 y propina aleatoria desactivada, la atención manual aporta 14 y el aderezo de la receta 20. El saldo pasa de 500 a 669. En la variante cercana a int.MaxValue solo caben 3 de propina después del precio. Se comprueban por separado ventas y propinas.
- Tras comer, la mesa queda sucia y pasa por limpieza antes de volver a estar disponible. En el caso de abandono se agota la paciencia antes de cocinar, sin pago ni consumo. Se exige un único evento de servicio fallido y disponibilidad inmediata.
- Ambos recorridos comprueban sillas, referencias del cliente, pedidos, reservas de mesa, estación y mostrador, elementos servidos, burbuja y barra de paciencia.

## Límites de EditMode

Se crean objetos temporales y se restauran los campos estáticos y las suscripciones de la prueba. SaveManager queda sin partida cargada. La llegada comienza en la reserva de mesa y la salida termina antes de navegar al exterior. No se simulan rutas, generación de clientes ni regreso al pool.

Se avanzan los iteradores del cliente y se usa `AdvancePatience`. En el abandono se fija el último límite en cero para que el iterador consuma el timeout una sola vez. La preparación usa el instante de habilitación de cada paso y la comida se acorta tras una iteración porque dependen del reloj de Unity. Se invoca la rutina de salida si el editor no la inició.

## Verificación

`python Reports/Dispatch/precompila.py` finalizó con código 0.

| Destino | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

Unity no se ejecutó por instrucción del usuario. Queda pendiente la ejecución de los tres casos EditMode. La revisión estática no confirmó un defecto que justificara modificar el juego.
