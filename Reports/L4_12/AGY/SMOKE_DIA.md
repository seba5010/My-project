# SMOKE_DIA · Un día de servicio en Villa del Chef

**Estado** — Roslyn compiló el juego y el editor con código de salida 0. Quedan pendientes la ejecución en Unity y la medición de duración.

## Ejecución

En Unity Test Runner, seleccionar **EditMode** y filtrar por la categoría `VDC_SMOKE_DIA`. Para el lanzador de pruebas de Claude, los argumentos de selección son `-runTests -testPlatform EditMode -testCategory VDC_SMOKE_DIA`.

La prueba es `VillaDelChef.EditorTests.SmokeDiaEditModeTests.DosClientesPaganYElCierreMuestraLasVentas`, en [SmokeDiaEditModeTests.cs](../../../Assets/_Projet/Scripts/Core/Editor/SmokeDiaEditModeTests.cs). Pertenece a `Assembly-CSharp-Editor`. No se encontró un ensamblado de pruebas PlayMode. Los dos paquetes de `_Drop` con plataformas vacías están deshabilitados y los ejecutores PlayMode del proyecto son herramientas de editor.

## Recorrido y verificaciones

1. Abre `02_Restaurant` con `EditorSceneManager.OpenScene` en modo aditivo. Si ya estaba abierta, usa copias de su mesa con sillas y de su estación en una escena temporal para conservar posibles cambios del usuario. Nunca guarda escenas.
2. Parte de un `SaveData` nuevo en memoria con partida iniciada, prólogo y tutorial completos. Usa el capital inicial de la partida, desbloquea `rec_completo_italiano` y carga los ingredientes exactos para dos raciones. Abre el restaurante y comprueba la admisión y el estado del guardado.
3. Adelanta el reloj minuto a minuto desde las 09:00. A las 12:00 y a las 20:00, `CustomerManager.InstantiateCustomer` genera un cliente `cust_normal`. Se reserva la misma mesa, se ocupa una silla y se confirma la comanda. La prueba comprueba que la orden pendiente corresponde al cliente.
4. Selecciona la estación por `requiredStation` de la receta. Reserva la parrilla, realiza la preparación y confirma la cocción con un `KitchenActor`. Avanza la paciencia y la cocción por el tiempo efectivo de la estación. Retira el plato terminado, comprueba su receta y lo entrega con `ReceiveDish`.
5. Ejecuta la rutina de pago del cliente. Cada servicio debe aumentar las ventas de platos y las monedas. Verifica la salida, la silla libre y la mesa sucia antes de limpiarla. Tras la limpieza exige mesa disponible, sin pedidos pendientes ni clientes activos.
6. A las 22:00 comprueba dos clientes servidos tanto en las estadísticas como en la partida en memoria, y el consumo de las dos raciones. Cierra el restaurante y exige saldo superior al inicial, ventas positivas iguales a `TotalDishSales` y resumen visible con esos ingresos. Así, una propina por sí sola no puede hacer pasar la prueba.
7. Desde el montaje hasta el cierre de las escenas temporales, `Application.logMessageReceived` registra errores, excepciones y aserciones de Unity. Cualquiera de ellos hace fallar la prueba.

## Aislamiento y límites

- El doble de `SaveManager` implementa `CurrentSave`, `SaveData`, `MarkDirty` y `SaveGame` en memoria. Se instala antes de abrir el restaurante. Se evita `StartNewGame` porque reinicia preferencias y puede borrar el guardado existente.
- Se desconecta `DayStatsTracker` del evento de cierre justo antes de cerrar para evitar que escriba el historial de `PlayerPrefs`. El panel `DaySummaryUI` recibe el cierre por su propia suscripción. Se restauran los gestores sustituidos, contadores, suscripciones del rastreador, escena activa y estado de azar.
- La semilla es 12022. Se fija el pedido y se usa `resuming=true` para omitir navegación y generación aleatoria. Por reflexión se enlazan los manejadores de servicio, se accede a la fábrica de clientes, se omite la espera entre pasos de preparación y se avanzan las rutinas de cobro y salida hasta el primer punto de suspensión. La duración de la animación de comer es cero. No se inyectan cobros ni eventos de venta.
- El límite NUnit es de 59 000 ms. La prueba es síncrona, con recorridos acotados y sin esperas en tiempo real. El límite evalúa la duración de la prueba, sin incluir el arranque del editor. Quedan fuera el desplazamiento físico, la selección autónoma del menú, las animaciones, la persistencia en disco y el cambio de fecha a medianoche.

## Verificación local sin Unity

Se recompilaron `Assembly-CSharp.dll` y `Assembly-CSharp-Editor.dll` con Roslyn del SDK .NET 10.0.401, usando las referencias y definiciones de Bee en UTF-8 y agregando explícitamente la prueba al listado del editor. Las salidas y los registros están en `Temp/SmokeDiaRoslyn/`. Hubo advertencias en otros archivos y ningún error. Se verificaron los nombres de la prueba y la categoría en la DLL, los símbolos usados por reflexión y, por lectura del YAML, una estación compatible y cuatro mesas disponibles con sillas. Estas comprobaciones aún requieren validación del comportamiento en Unity.
