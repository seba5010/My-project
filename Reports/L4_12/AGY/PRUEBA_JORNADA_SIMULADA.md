# PRUEBA_JORNADA_SIMULADA

24 de diciembre de 2026 · Villa del Chef · EditMode

## Resultado

`python Reports/Dispatch/precompila.py` terminó con código 0 en la revisión final.

| Configuración | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

La validación fue de compilación. Por instrucción del dueño no se ejecutó Unity. Queda pendiente confirmar las aserciones en EditMode, incluida la reflexión sobre métodos privados y el avance de corrutinas.

## Escenario

`Assets/_Projet/Scripts/Core/Editor/JornadaSimuladaEditModeTests.cs` contiene una jornada parametrizada para niveles 1 y 2, categoría `PRUEBA_JORNADA_SIMULADA`.

1. Se abre el restaurante con capacidad configurada en cinco y tres mesas disponibles. La prueba consulta el método real CanAdmitCustomers antes de registrar cada llegada. Con dos clientes y una silla libre verifica que la tercera entrada se rechace. Tras la primera salida comprueba que vuelva a admitirse.
2. El jugador cocina y entrega un completo italiano. La primera comanda se confirma automáticamente para evitar la propina manual. WorkerController reserva y toma la segunda comanda, y su KitchenActor cocina y recoge el té. La entrega identifica al ayudante. La paciencia se fija al 50 % al servir para excluir propinas aleatorias y bonificaciones por aderezo.
3. Se comprueba el saldo inicial más los sellPrice leídos de rec_completo_italiano y rec_te. Los valores actuales son 140 y 70, un ingreso esperado de 210 monedas. Se esperan dos cobros, dos servicios registrados y guardado diferido pendiente. Se mide la ausencia de escrituras durante el servicio entre apertura y cierre, ya que los cambios de admisión llaman a SaveGame. El mock mantiene todo en memoria.
4. El tercer cliente consume una fracción de paciencia con AdvancePatience. Se fija el saldo de paciencia a cero para que WaitEatPayAndLeave procese el abandono sin depender del delta de EditMode. Se comprueba la cancelación antes de cerrar. Se detiene el desplazamiento de salida y se avanzan las dos etapas del watchdog con 17 y 15 segundos.
5. Al cerrar se comprueban el pool, las mesas limpias, las sillas, las reservas del ayudante, las comandas visibles y el diccionario interno del tablero. El reloj pasa de las 23:58 del día 1 a medianoche del día 2. Se exige un solo evento OnNewDay y coincidencia con ambos campos de día del guardado.

## Alcance técnico

Se extrajeron helpers internos en las cuatro pruebas de referencia para compartir montaje, mock, inventario y cocción (CicloServicioCompleto), enlace de silla (ClientesCiclo), avance del cierre (CierreClientesAtascados) y carga del reloj (JornadaGuardados). Se simulan el alta y asiento tras validar admisión, el desplazamiento, los tiempos de preparación y comida y la coordinación de tareas del ayudante. No se ejercitan selección aleatoria de personajes, navegación ni planificación autónoma del trabajador.

TearDown desuscribe eventos, cierra el tablero, retira estaciones y destruye también clientes y platos que pudieron separarse de la raíz. Restaura singletons y el estado del generador aleatorio. No se identificó un defecto de producción que justificara cambios. Se conservaron SaveData.cs, fórmulas, precios, paciencia, tutorial y arte.
