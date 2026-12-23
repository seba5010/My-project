# REV_LOOP_SERVICIO · Villa del Chef

Revisión del 22 de diciembre de 2026. Las referencias de código parten de `Assets/_Projet/Scripts/`. Las líneas corresponden a la copia de trabajo revisada, con otros agentes editando en paralelo.

## Resultado de compilación

Roslyn 5.9.0 del SDK .NET 10.0.401, C# 9, biblioteca, referencias y símbolos de los dos proyectos de Unity, incluidas las fuentes nuevas de `Assets/_Projet` aún ausentes del proyecto generado. Compilé Editor contra la DLL del juego de cada pasada. Las respuestas de compilador, DLL y registros quedan en `Temp/RevServicio/antes/` y `Temp/RevServicio/final/`.

| Ensamblado | Fuentes antes → final | Errores antes → final | Advertencias antes → final |
|---|---:|---:|---:|
| Assembly-CSharp | 386 → 386 | 0 → 0 | 75 → 75 |
| Assembly-CSharp-Editor, incluido EditMode | 342 → 343 | 0 → 0 | 0 → 0 |

Sin diagnósticos nuevos al comparar archivo, código, mensaje y multiplicidad, ignorando desplazamientos de línea. Persisten 44 CS0649, 26 CS0618, 3 CS0169, 1 CS0414 y 1 CS1701. Este último corresponde a la referencia netstandard de System.Collections.Immutable. La base es el estado local antes de esta revisión. También pasó `git diff --check` para los cuatro archivos de ejecución intervenidos.

No ejecuté Unity, NUnit, PlayMode ni una build Android. La revisión funcional se basa en código y datos serializados. Las seis pruebas EditMode nuevas compilaron y quedan pendientes de ejecución.

## Cuatro correcciones

Las pruebas están en `Managers/Editor/ServiceLoopEditModeTests.cs`. Usan un guardado en memoria.

1. **Se perdían elaboraciones de la mesa de amasado al cargar.** `Crafting/CraftingStation.cs:178` consume los insumos al iniciar. `Managers/CraftingManager.cs:174` guarda el ID, pero la búsqueda de la línea 143 solo cubría el catálogo de CraftingRecipes. Los tres ID de `prep_partir_papaya`, `prep_cortar_papaya` y `prep_amasar_churrasca` provienen de Recipes y se convierten en ejecución en `Cooking/ApplianceWorkstation.cs:175-212`. Verifiqué que ninguno existe como craft independiente. Ahora `Managers/CraftingManager.cs:216-225` recupera la conversión de la propia mesa si falla la búsqueda ordinaria. Conserva el progreso, la salida y el cálculo offline existente. Prueba en línea 84, tres casos en curso o listos.
2. **El menú descartaba preparaciones posibles.** `Managers/RecipeManager.cs:460-467` exige una estación para cada intermedio. La búsqueda anterior solo conocía la estación de cocción equivalente o un craft de plato final. La mesa inicial es MesaAmasado, según `Building/BuildManager.cs:1331`. Ahora `Managers/RecipeManager.cs:527-534` reconoce esa mesa activa para los intermedios válidos de MesaPreparacion, con el mismo criterio de `Cooking/ApplianceWorkstation.cs:186`. Prueba en línea 108 con la cadena real del dulce de papaya, cocina activa y mesa deshabilitada o habilitada.
3. **El mostrador podía habilitar pedidos imposibles de entregar.** Un plato cocinado y sin reserva podía estar vencido y suplir una estación ausente. Tanto `Restaurant/DeliveryCounter.cs:354-365` como `Customers/CustomerController.cs:2516` rechazan la entrega en ese estado. Ahora la consulta individual, el listado y las preferencias de pedido normal y narrativo usan `IsSafeToServe` en `Managers/RecipeManager.cs:380-408` y `Customers/CustomerController.cs:2271,2360`. Prueba en línea 129 con un plato fresco que pasa a estar vencido y sin estación alternativa.
4. **Una entrega rápida podía quedar fuera de comandas y del resumen.** Antes, la mesa admitía entregas mientras se esperaba el diálogo de pedido. Al terminar el diálogo, `UI/OrderBoardService.cs:147-159,356-358` ignoraba el ticket ya servido. Sin registro tampoco había resultado al pagar. `Customers/CustomerController.cs:2591-2599,2638-2640` ahora registra la comanda, inicializa la paciencia y publica el evento durante la confirmación. La rutina respeta una entrega inmediata en la línea 1561. Prueba en línea 147 con toma manual, tablero real, entrega inmediata y evento de pago simulado.

## Recorrido del servicio

| Etapa | Verificación |
|---|---|
| Entrada y apertura | `UI/PrologueController.cs:80,1024-1029` dirige al restaurante. `Core/CityAccessConfig.cs:40,55-74` bloquea la ciudad por defecto. `Managers/CustomerManager.cs:400-445,564-569` controla apertura, cupo, mesas y grupos. |
| Reserva y asiento | `Customers/CustomerController.cs:1309-1372,2902-2987` limita los reintentos y cancela la reserva si falla la ruta. `Customers/CustomerPartyController.cs:166-210,269-335` busca mesa para el grupo y libera la reserva al completar o disolver. |
| Pedido y espera | `Customers/CustomerController.cs:1508-1558,1633-1671,2032-2053` revalida la receta, toma automáticamente la comanda a los 25 s y procesa el agotamiento de paciencia una vez. `UI/OrderBoardUI.cs:380` consulta el servicio. El trabajo en curso ralentiza la pérdida de paciencia. |
| Inventario y cocina | `Inventory/InventoryManager.cs:238-274` suma requisitos por ID normalizado. `Cooking/CookingStation.cs:261-312,370-407` revalida y consume al confirmar, cocina y crea el plato. `Cooking/ApplianceWorkstation.cs:105-111,302-356` genera lavado y descongelado, consume y permite recoger. Los platos congelados pasan por descongelado antes del recalentado en `Managers/PreservationManager.cs:565-605,788-791`. |
| Cancelación y recogida | `Cooking/KitchenActor.cs:144-175,179-223,415-449,603-629,683-711` limita espera y desplazamiento, y libera tareas y huecos. `Cooking/CookingStation.cs:74-78,348-354` y `Cooking/ApplianceWorkstation.cs:71,380-384` cancelan al desactivar y deshacen la preparación. No identifiqué una tarea huérfana permanente en esas rutas. |
| Emplatado y entrega | `Restaurant/DeliveryCounter.cs:312-364` deposita y busca por receta. `Cooking/KitchenActor.cs:248-309` reserva y vuelve a comprobar la comanda. `Workers/WorkerController.cs:1024,1083,1153-1170` cubre la entrega automática. `Customers/CustomerController.cs:2502-2551` valida estado, seguridad y receta. `Restaurant/Table.cs:948-978,1011-1079` coloca y marca servido. |
| Consumo, pago y salida | `Customers/CustomerController.cs:1715-1762,1909-1936,2056-2061` separa la entrega del cobro único, con propina, XP y reputación. `Economy/EconomyManager.cs:265-295` desglosa los ingresos. `Customers/CustomerController.cs:2701-2743` libera o ensucia la mesa y emite la salida aun si falla la ruta. Limpieza manual en `Restaurant/Table.cs:101-103,1577-1596` y automática en `Workers/WorkerController.cs:1327-1356`. |
| Cierre | `Managers/WorldClockManager.cs:109-120` anuncia el cambio de fecha. El resumen depende del cierre del servicio. `Managers/RestaurantOperatingManager.cs:107-119,144-161` detiene admisiones y espera la salida de los clientes activos. `Managers/DayStatsTracker.cs:247-280` registra ventas, propinas e historial. `Restaurant/ShiftSummaryService.cs:142-175,236-250` deduplica resultados y cierra el turno. `UI/DaySummaryUI.cs:492-503` muestra el resumen al pasar a Closed. |

## Pausa, Android y carga

- `UI/PauseMenuUI.cs:797,818` cambia la escala temporal. Paciencia, cocina y electrodomésticos avanzan con tiempo de juego en `Customers/CustomerController.cs:1640`, `Cooking/CookingStation.cs:191-223`, `Cooking/ApplianceWorkstation.cs:74-80` y `Managers/CraftingManager.cs:73-88`. `Save/SaveManager.cs:362-378` guarda al suspender y no suma el intervalo al volver al mismo proceso. La frescura sí consulta UTC en `Cooking/DishInstance.cs:295-305`, por lo que un plato puede vencer durante la pausa.
- Si Android termina el proceso, `Save/SaveManager.cs:459-465,507,1088-1110` calcula tiempo offline con tope de ocho horas y captura estaciones, mostrador, mesas, clientes y trabajos cuando el mobiliario está inicializado. `Cooking/CookingRules.cs:17-21`, `Cooking/CookingStation.cs:507-535`, `Cooking/ApplianceWorkstation.cs:399-417` y `Managers/CraftingManager.cs:226-250` aplican el avance al restaurar. Una cocción puede quemarse mientras la paciencia se recupera del valor guardado.
- `Managers/CustomerManager.cs:134-252` espera al mobiliario y restaura clientes individuales en espera con mesa, silla, identidad y receta válidas. `Customers/CustomerController.cs:1580-1630` recupera el ticket sin repetir el evento.

## Pendientes verificados

- **Retirada de platos de otras comandas.** Si dos mesas esperan la misma receta y una agota la paciencia, `Customers/CustomerController.cs:1640-1652` llama a `Restaurant/DeliveryCounter.cs:73-90`. Este recorre todos los platos sin reserva de esa receta y guarda en frío los que admite `Managers/PreservationManager.cs:642-675`. Puede retirar el plato que la otra mesa aún necesita. Reportado por tratarse del mostrador en edición.
- **La tienda puede entregar un insumo que no vuelve al ID solicitado.** `Phone/PhoneShopService.cs:36-40,221-222,307-325,438` envía cebolla y choclo congelados. En `Assets/_Projet/Resources/Ingredients/`, las líneas 27 de `ing_cebolla.asset` e `ing_choclo.asset` enlazan las variantes congeladas y las líneas 28 de `ing_cebolla_congelada.asset` e `ing_choclo_congelado.asset` apuntan a las variantes lavadas. `Cooking/ApplianceWorkstation.cs:110` sigue esos enlaces. `Inventory/InventoryManager.cs:122-161` mantiene distintos los ID lavados y base. Afecta, por ejemplo, a `Resources/CraftingRecipes/craft_cebolla_picada.asset:22` y `craft_choclo_pastelera.asset:22`. Es una limitación de esa vía de abastecimiento. Los procesados también pueden comprarse. Phone y datos quedan fuera del alcance.
- **No se conserva todo el turno tras reiniciar.** `Customers/CustomerController.cs:1580-1585` excluye grupos y clientes que ya comen. Una mesa servida sin comensal pasa a sucia al cargar en `Restaurant/Table.cs:1786-1790` y `Managers/CustomerManager.cs:242-252`. Si aún no se había cobrado, ese pago se pierde. Los contadores del turno abierto y sus resultados son de sesión en `Managers/DayStatsTracker.cs:83-90,271-280` y `Restaurant/ShiftSummaryService.cs:130-140`. El resumen puede quedar parcial. No modifiqué SaveData ni inferí cobros.
- **Disolución de grupo durante una comida.** Si vence la espera de un integrante, `Customers/CustomerController.cs:1668-1671` disuelve el grupo. `Customers/CustomerPartyController.cs:317-335` hace salir también a quien esté comiendo. `Customers/CustomerController.cs:2570-2575,2648-2649` detiene su rutina antes del pago de la línea 1909. Se libera la mesa, pero ese integrante no paga. Dejé intacta la regla de abandono grupal porque decidir si se cobra una comida interrumpida cambia el comportamiento económico.

No modifiqué los archivos reservados, escenas, arte, SaveData ni fórmulas de precios o tiempos.

## FIX_LOOP2

Revisión del 22 de diciembre de 2026. Quedan corregidos los pendientes de retirada de platos y compra de insumos de la sección anterior. Las rutas de código parten de `Assets/_Projet/Scripts/`.

### Mostrador y paciencia

`Customers/CustomerController.cs:1659-1670` quita la comanda vencida antes de pedir el guardado. `Restaurant/DeliveryCounter.cs:73-137` cuenta las comandas restantes de la misma receta en mesas activas, una por comensal en espera. Excluye las ya servidas y las que tienen una entrega reservada. Deja en el mostrador un plato disponible por cada pedido pendiente y ofrece solo el excedente a conservación. La selección y `FindMatchingDish` en `Restaurant/DeliveryCounter.cs:400-410` usan el mismo criterio de cocción, reserva, receta y seguridad. Un plato vencido o reservado no cubre la demanda libre.

### Cálculos por fotograma

- `Customers/CustomerController.cs:420-449` conserva el resultado de compatibilidad por género y referencia del arreglo de preferencias, que se reemplaza al reutilizar el comensal. Omite consultar la radio fuera de la mesa o sin avance de escucha. Mientras escucha, sigue comprobando la reproducción efectiva. `Economy/MusicTasteTipPolicy.cs:258-272` comparte la acumulación y el límite de escucha con la ruta anterior. Se mantienen los criterios de normalización y las fórmulas.
- `Customers/CustomerController.cs:678-693,834` evita leer el texto de receta cuando la burbuja lo oculta por tener icono. Revisé los umbrales de barra y cuenta atrás en `Customers/CustomerController.cs:359-416`, la consulta periódica de cocina en `Customers/CustomerController.cs:2051-2068` y el orden de dibujo en `Customers/CustomerController.cs:3039-3067`. Ya limitan el trabajo por cambios de estado, tiempo o posición. `Managers/CustomerManager.cs:268-283` ya retorna tras restaurar y abrir. El cálculo de llegadas de `Managers/CustomerManager.cs:400-425` se ejecuta por intervalos. Dejé ese archivo intacto.

### Compras del teléfono

`Phone/PhoneShopService.cs:36-42,213-224` entrega frescos los ID `ing_cebolla` e `ing_choclo`. Verifiqué los GUID de los ingredientes requeridos en `Assets/_Projet/Resources/CraftingRecipes/craft_cebolla_picada.asset:22` y `craft_choclo_pastelera.asset:22`. La compra individual y el carrito resuelven el mismo producto en `Phone/PhoneShopService.cs:309,440`. Directo añade el ID de la orden en las líneas 327 y 478. Paquete lo añade al reclamar en la línea 597. La corrección aplica a compras nuevas. Los paquetes anteriores conservan el ID registrado.

### Pruebas y compilación

Agregué seis casos EditMode en `Managers/Editor/ServiceLoopEditModeTests.cs`. La línea 152 cubre dos mesas, dos comensales pendientes, platos vencidos y reservados y selección del excedente. La línea 211 comprueba cambios de género y preferencias. Las líneas 228-272 cruzan compra individual y carrito con Directo y Paquete, verifican cantidades, rechazo del segundo retiro y los requisitos de las dos preparaciones. El guardado de prueba permanece en memoria.

Roslyn 5.9.0, C# 9, SDK .NET 10.0.401. Registros, respuestas y DLL en `Temp/RevServicio/FIX_LOOP2/`.

| Ensamblado | Fuentes | Errores | Advertencias |
|---|---:|---:|---:|
| Assembly-CSharp | 386 | 0 | 75 |
| Assembly-CSharp-Editor con EditMode | 343 | 0 | 0 |

Las advertencias coinciden con `Temp/RevServicio/final/` al comparar archivo, código, mensaje y multiplicidad sin coordenadas. No ejecuté Unity ni las pruebas EditMode. La revisión de rendimiento fue estática, sin mediciones en dispositivo.
