# QA economía de los primeros cinco días · Villa del Chef

## Caja y clientes

Capital inicial **$250.000 CLP**. En los días 1 a 5, sin compras opcionales ni pérdidas de comida, el mínimo para conservar la caja es **0 clientes diarios**. No encontré arriendo ni sueldo diario descontado. ChileEconomyPrices asigna $29.300 a WorkerSO.hireCost como incorporación, sin uso de ese campo para cobrar en los scripts de juego revisados. No lo imputé.

Con reposición exacta y una venta por cliente, **1 cliente** deja ganancia con Directo en cualquiera de los platos analizados. Con Buzón, una vez comprado el carrito diario, hacen falta ⌈1.500 / margen base⌉ clientes del mismo plato para cubrir el despacho, o una combinación de márgenes base que sume al menos $1.500. Si se pide un paquete separado por plato con margen negativo, aumentar el volumen repite la pérdida.

### Saldos al cierre en CLP

Escenario de equilibrio para rec_completo_italiano, nivel 1, parrilla. Se repone lo vendido el mismo día. Es una prueba de umbral, sin pronóstico de afluencia ni niveles. El pan cuesta 80, la vienesa cocida 150, la palta molida 100, el tomate picado 60 y la mayonesa 50. Venta 1.400. Directo cuesta 551 con redondeo por línea. Dos ventas en un paquete dejan 2 × 960 − 1.500 = 420.

| Día | Sin operar | Directo, 1 cliente/día | Buzón, 1 cliente/día | Buzón, 2 clientes/día juntos |
|---|---:|---:|---:|---:|
| 1 | 250.000 | 250.849 | 249.460 | 250.420 |
| 2 | 250.000 | 251.698 | 248.920 | 250.840 |
| 3 | 250.000 | 252.547 | 248.380 | 251.260 |
| 4 | 250.000 | 253.396 | 247.840 | 251.680 |
| 5 | 250.000 | 254.245 | 247.300 | 252.100 |

Con un solo paquete para los cinco días y un completo diario el saldo final es $253.300. El Buzón se paga al pedir y se reclama después de 120 segundos UTC. Si se acumula stock, el dinero sale antes de la venta.

## Margen por receta en CLP

Lectura estática de Resources/Recipes e Ingredients por GUID y cantidad. Se omiten preparaciones intermedias como ventas. Se usan porciones compradas del ID requerido, sin descuentos de relación, milagros, mermas, inventario gratuito ni bonos. El té sustituye agua hervida sin precio de compra por una porción de agua potable de $40 según craft_hervir_agua (rendimiento 1). El piso de venta conserva el cálculo original sobre buyPrice.

ChileEconomyPrices.ApplyToLoadedResources aplica IngredientUnitPrices antes de GetDishPrice. Venta = máximo entre carta y piso redondeado hacia arriba a centenas sobre ⌊17 × costo / 10⌋ + 40. PhoneShopPricing.TryGetTotal agrega ⌈subtotal / 4⌉ por línea en Directo. PhoneShopService descuenta la tarifa repetida desde la segunda línea del carrito en Paquete. Límite de 20 unidades por línea.

Base, Directo y Buzón son **márgenes** después de restar el costo respectivo para un plato. Buzón supone un carrito exclusivo para ese plato. Mín. es el número de platos por paquete para empatar o ganar. El asterisco indica equipo adicional según la distribución inicial R15. ProductionContracts permite usar horno industrial para recetas de horno. La compatibilidad de estación no garantiza desbloqueo, herramientas, visibilidad del catálogo ni disponibilidad inmediata tras descongelar.

| Nivel | ID sin rec_ | Estación | Venta | Ingredientes | Base | Costo directo | Directo | Buzón | Mín. |
|---:|---|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | apple_pie | Horno | 1.700 | 560 | 1.140 | 700 | 1.000 | -360 | 2 |
| 1 | bebida_frutilla | Juguera* | 1.300 | 430 | 870 | 538 | 762 | -630 | 2 |
| 1 | bebida_mandarina | Juguera* | 750 | 240 | 510 | 300 | 450 | -990 | 3 |
| 1 | bebida_manzana | Juguera* | 750 | 240 | 510 | 300 | 450 | -990 | 3 |
| 1 | burger | Parrilla | 3.650 | 1.190 | 2.460 | 1.488 | 2.162 | 960 | 1 |
| 1 | cafe | Cafetera* | 1.050 | 340 | 710 | 425 | 625 | -790 | 3 |
| 1 | completo_italiano | Parrilla | 1.400 | 440 | 960 | 551 | 849 | -540 | 2 |
| 1 | ensalada_chilena | Cocina | 950 | 310 | 640 | 388 | 562 | -860 | 3 |
| 1 | fries | Freidora | 1.350 | 440 | 910 | 550 | 800 | -590 | 2 |
| 1 | hallulla | Horno | 900 | 290 | 610 | 363 | 537 | -890 | 3 |
| 1 | hotdog | Parrilla | 1.500 | 480 | 1.020 | 600 | 900 | -480 | 2 |
| 1 | lemon_pie | Horno | 1.800 | 580 | 1.220 | 725 | 1.075 | -280 | 2 |
| 1 | pan_amasado | Horno | 900 | 290 | 610 | 363 | 537 | -890 | 3 |
| 1 | pizza | Horno | 2.200 | 720 | 1.480 | 900 | 1.300 | -20 | 2 |
| 1 | queque_chocolate | Horno | 1.300 | 420 | 880 | 525 | 775 | -620 | 2 |
| 1 | ramen | Cocina | 5.300 | 1.730 | 3.570 | 2.163 | 3.137 | 2.070 | 1 |
| 1 | steak | Parrilla | 5.400 | 1.750 | 3.650 | 2.188 | 3.212 | 2.150 | 1 |
| 1 | strawberry_cake | Horno | 2.850 | 930 | 1.920 | 1.163 | 1.687 | 420 | 1 |
| 1 | sushi | Cocina | 3.400 | 1.100 | 2.300 | 1.375 | 2.025 | 800 | 1 |
| 1 | tacos | Parrilla | 3.550 | 1.160 | 2.390 | 1.450 | 2.100 | 890 | 1 |
| 1 | te | Hervidor* | 700 | 260 | 440 | 325 | 375 | -1.060 | 4 |
| 1 | tostadas | Tostadora* | 250 | 80 | 170 | 100 | 150 | -1.330 | 9 |
| 1 | waffle | Cocina | 1.900 | 610 | 1.290 | 763 | 1.137 | -210 | 2 |
| 2 | as_italiano | Parrilla | 3.050 | 990 | 2.060 | 1.238 | 1.812 | 560 | 1 |
| 2 | completo_completo | Parrilla | 1.400 | 420 | 980 | 526 | 874 | -520 | 2 |
| 2 | dobladitas | Horno | 900 | 290 | 610 | 363 | 537 | -890 | 3 |
| 2 | pebre | Cocina | 1.100 | 350 | 750 | 438 | 662 | -750 | 2 |
| 3 | ave_palta | Cocina | 1.950 | 630 | 1.320 | 788 | 1.162 | -180 | 2 |
| 3 | barros_jarpa | Parrilla | 2.850 | 920 | 1.930 | 1.150 | 1.700 | 430 | 1 |
| 3 | completo_dinamico | Parrilla | 1.500 | 520 | 980 | 651 | 849 | -520 | 2 |
| 3 | sopaipillas | Freidora | 800 | 260 | 540 | 325 | 475 | -960 | 3 |
| 3 | sopaipillas_pasadas | Cocina | 1.150 | 380 | 770 | 475 | 675 | -730 | 2 |

## Hallazgos y decisiones

- Ningún plato pierde frente a sus ingredientes ni con Directo. Con Buzón individual pierden 24 de 32, incluidos 18 de los 26 compatibles por estación inicial. Los ocho rentables son burger, ramen, steak, strawberry_cake, sushi, tacos, as_italiano y barros_jarpa. Recomiendo al dueño mostrar el costo por porción al agrupar compras. No modifiqué el balance.
- CustomerController parte de sellPrice. Con satisfacción superior al 60 % y sorteo favorable según tipProbability, redondea el 10 % por tipMultiplier. Sin ficha usa probabilidad 0,5 y multiplicador 1. Grupo suma 2 % si hubo propina y comanda manual añade 10 % independiente. Aderezos, música, maestría y eventos pueden aumentar el ingreso. El cálculo de equilibrio prescinde de todos ellos.
- ExpansionManager usa costGold actualizado por ExpansionPrices. Taller $220.300, huerto $300.000, terraza $359.100, cocina $476.300 y mercado $551.600. Solo el taller cabe en la caja inicial por precio y dejaría $29.700, sujeto a desbloqueo. Para recuperar una inversión opcional en cinco días con Directo, dividir su costo por cinco veces el margen directo y redondear hacia arriba. El taller exigiría 52 completos diarios.
- No encontré doble débito ni saldo negativo en los flujos revisados. EconomyManager limita el saldo al cargar y restaurar, satura al acreditar y valida fondos antes de restar. La sobrecarga con origen delega un solo débito. El teléfono revierte fallos de entrega directa o guardado y reclamar un paquete no vuelve a cobrar.
- Corregí KitchenEquipmentView.Buy, que daba éxito aunque fallara la entrega. MarketUI, VendorController y MoteCartVendor usaban AddItem, que podía devolver éxito incluso sin espacio. TryAddPurchase comprueba capacidad antes de modificar existencias y permite aplicar los reembolsos. QuickBuy rechaza un total que desbordaría el entero de 32 bits.
- Pruebas EditMode en ChileEconomy2026EditModeTests para capacidad agotada o parcial, tarifa por línea y desbordamiento telefónico. Inventario inactivo en memoria sin cargar ni guardar partida. Revisión estática, sin ejecutar Unity ni simular pedidos en escena.
