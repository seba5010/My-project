# Rutas de clientes · 22 de diciembre de 2026

Se aplicaron los ocho arreglos de `REVISION_RUTAS.md`. Las rutas de código son relativas a `Assets/_Projet/Scripts/`.

## Cambios

1. **Oscilación y reserva individual.** `Customers/CustomerController.cs:2783-2833` mide la mejor distancia a cada celda. Solo una mejora acumulada de 0,003 unidades reinicia el contador de 1,5 s. El límite total por tramo es 1,5 s más el doble del tiempo de marcha previsto. Tras agotar las replanificaciones y el segundo intento de silla, libera la reserva antes de salir en `Customers/CustomerController.cs:1196-1229`.
2. **Sesiones del grupo.** `Customers/CustomerPartyController.cs:54-76`, `Customers/CustomerPartyController.cs:106-130` y `Customers/CustomerPartyController.cs:269-291` separan visitas terminadas de comidas con afinidad. Al volver al pool se vacía la referencia del miembro conservando el índice de silla. La reserva continúa para los demás en `Customers/CustomerController.cs:1005-1021`. La asignación y la disolución comprueban grupo y sesión en `Customers/CustomerPartyController.cs:186-191` y `Customers/CustomerPartyController.cs:305-334`.
3. **Ayudante nuevo.** `Customers/CustomerController.cs:2729-2764` actualiza las excepciones físicas al empezar a caminar y al recibir `OnWorkersChanged`. Se desuscribe en `OnDisable`. Se reutilizó el evento de `Managers/WorkerManager.cs:24` sin modificar ese archivo.
4. **Salida común.** `Customers/CustomerController.cs:1187` y `Customers/CustomerController.cs:1229` delegan en la misma rutina. La guarda por visita en `Customers/CustomerController.cs:2442` y `Customers/CustomerController.cs:2507-2515` permite que recuperación de servicio haya marcado previamente `Leaving`. La salida prueba puerta y alternativas, publica una vez y devuelve al pool en `Customers/CustomerController.cs:2586-2604`.
5. **Perímetro lejano.** `Customers/CustomerController.cs:2835-2844` comprueba la celda física final incluso con una ruta vacía. Al salir solo acepta una celda transitable en el umbral o a un paso cardinal. Se conserva el acceso perimetral a los muebles.
6. **Diálogo interrumpido.** `Customers/CustomerController.cs:948-964` y `Customers/CustomerController.cs:1005-1009` limpian el foco, ocultan el texto narrativo y restauran la visibilidad normal de los textos en ambas transiciones del pool.
7. **Mesa sin servicio.** `Customers/CustomerPartyController.cs:289-303` y `Customers/CustomerPartyController.cs:323` comparten la cancelación de la reserva propia. Solo se solicita limpieza si hubo servicio, se confirmó una comida o queda vajilla.
8. **Respuesta única.** `Customers/CustomerController.cs:2847-2862` calcula los cuatro vecinos desde `exitGridPos` y entrega el resultado definitivo una vez, también si falta la grilla.

## Pruebas y verificación

Se revisaron con `rg` las expectativas de `Core/Editor/NPCIntegrationSuiteEditModeTests.cs:72-87` y `Core/Editor/CustomerOrderBubbleTests.cs:53-60`, `Core/Editor/CustomerOrderBubbleTests.cs:129-170` y `Core/Editor/CustomerOrderBubbleTests.cs:207`. Los pies siguen siendo físicos al caminar y trigger al sentarse en `Customers/CustomerController.cs:2729`, `Customers/CustomerController.cs:1255` y `Customers/CustomerController.cs:1295`.

| Prueba EditMode nueva | Cobertura |
| --- | --- |
| `Core/Editor/RutasClientes2EditModeTests.cs:62` | Oscilación lateral, replanificación, segundo intento y liberación antes de salir |
| `Core/Editor/RutasClientes2EditModeTests.cs:112` | Reutilización de A mientras B conserva la reserva y liberación limpia al salir B |
| `Core/Editor/RutasClientes2EditModeTests.cs:152` | Disolución con un vínculo de grupo obsoleto |
| `Core/Editor/RutasClientes2EditModeTests.cs:173` | Diálogo interrumpido en ambas transiciones del pool |
| `Core/Editor/RutasClientes2EditModeTests.cs:193` | Callback único con éxito, vecinos bloqueados y grilla ausente |
| `Core/Editor/RutasClientes2EditModeTests.cs:217` | Rechazo de ruta vacía al otro extremo de un obstáculo |

Roslyn del SDK .NET 10.0.401 compiló con C# 9 y copias de los archivos de respuesta de Bee de `1900b0aE.dag`. Se redirigieron las salidas a `Temp/Rutas3Roslyn/` y se incluyó el archivo de pruebas nuevo en la compilación de Editor. Editor usó la referencia del ensamblado de juego recién compilado.

| Ensamblado | Errores | Advertencias |
| --- | ---: | ---: |
| Assembly-CSharp | 0 | 8 |
| Assembly-CSharp-Editor | 0 | 0 |

Las ocho advertencias corresponden a llamadas obsoletas de búsqueda de objetos, un campo sin uso y la serialización de un diccionario. No se ejecutó Unity. Quedan pendientes la ejecución de EditMode y la validación física en PlayMode.
