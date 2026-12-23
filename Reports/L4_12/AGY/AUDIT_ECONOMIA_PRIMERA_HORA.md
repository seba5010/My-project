# Villa del Chef · Economía de la primera hora

**Dictamen.** El restaurante inicial puede financiar su propia operación y llegar al nivel 5. No daría por garantizada la recuperación de toda partida. Los 39 platos visibles de niveles 1–5 dejan margen con Directo, pero 26 pierden dinero si se encarga un Paquete independiente para una sola ración. La caja puede agotarse y el generador de pedidos sigue ofreciendo platos sin revisar ingredientes. El riesgo más inmediato es comprar una expansión con el saldo justo.

Auditoría estática del 21-12-2026, partida nueva, solo restaurante. Sin ejecutar Unity ni consultar resultados de tests. Todas las rutas parten de `Assets/_Projet/`. Importes en CLP, punto de miles. Los tiempos de llegada a las metas son escenarios calculados, sin telemetría. Se mantienen los 250.000 iniciales y todos los precios de expansión.

## 1. Resultados para 60 minutos

| Concepto acumulado | 60 cobros | 30 cobros |
|---|---:|---:|
| Capital | 250.000 | 250.000 |
| Venta de carta | 155.000 | 74.200 |
| Bono por maestría antes del frenesí | 3.102 | 0 |
| Ingreso adicional por frenesí | 36.516 | 16.700 |
| Propina presupuestada | 0 | 0 |
| **Ingresos de servicio por hora** | **194.618** | **90.900** |
| Reposición Directo | −62.895 | −30.098 |
| Ayudante y mobiliario nuevo | 0 | 0 |
| **Resultado operativo por hora** | **131.723** | **60.802** |
| Tutorial completado | 15.000 | 15.000 |
| **Saldo antes de invertir** | **396.723** | **325.802** |
| XP acumulada / nivel / estrellas | 2.848 / 5 / 12 | 1.390 / 4 / 6 |
| Invitación al ayudante | 2:57 | 5:57 |
| Primera compra posible de Huerto | 24:57 | 49:57 |
| Saldo final si se compra solo Huerto | 96.723 | 25.802 |

Las últimas dos filas suponen que el Huerto no altera la secuencia de ventas. No se cultiva ni se paga por parcelas en la simulación. Su compra suma 100 XP y mantiene los niveles finales. En el escenario de 60 cobros adelanta el nivel 5 al servicio 49 (48:57).

### Cómo reproducir la hora

- Abrir en el segundo 0. Simular un pago en el segundo `60 × k − 3` o `120 × k − 3`, con k desde 1. Son dos hipótesis de rendimiento de un jugador, incluyendo desplazamientos, menús, reposición y tiempos muertos. No se deja al comensal esperando 60 o 120 segundos. Se cuentan solo pagos exitosos, sin gasto en comandas fallidas. El juego elige pedidos con preferencias y horario (`Scripts/Managers/RecipeManager.cs`, ChooseOrderRecipe). La mezcla no es una distribución observada.
- Repetir en orden los siguientes sufijos de `Resources/Recipes/rec_*.asset` hasta completar los pagos. **completo_italiano, fries, pan_amasado, pizza, steak, ensalada_chilena, ramen, waffle, tacos, sushi, lemon_pie, strawberry_cake**. Son 12 de los 14 platos N1 con estación inicial. Cada vuelta suma 31.000 de venta, 10.060 de insumos base, 12.579 en Directo por ración, 165 s de cocción nominal y 557 XP con cliente normal. La cocción nominal ocupa 825 de 3.600 s para 60 platos, dejando en promedio 46,25 s por pago para el resto. El jugador puede solapar tareas.
- Se usa `Resources/Customers/cust_normal.asset` como cliente de referencia (+15 XP). Sin cobros de misiones, descuentos, milagros, propinas ni compras de equipo. Se computa terminar el tutorial al terminar el primer servicio (+15.000 y +25 XP, `Scripts/Managers/TutorialManager.cs:238–246`). Si no se termina, restar esos importes y recalcular hitos. El primer paso acepta entrega telefónica con Huerto cerrado y el servicio exige un cliente satisfecho (114–154).
- Reponer cada insumo consumido a precio completo, sin merma ni acopio. El gasto incluye mantener las existencias iniciales equivalentes. El paquete de bienvenida no es ingreso en efectivo. `Scripts/Core/RestaurantBootstrap.cs:1103–1118` entrega una vez 5 de cada uno de meat, bread, cheese, strawberry y potato, condicionado a starterItemsGranted. `Scenes/02_Restaurant.unity:14793` tiene defaultStartingItems vacío. Ahorrar parte de la reposición mejora la caja si se consume ese stock. La fresa caduca a los 720 s según `Resources/Ingredients/ing_strawberry.asset`. La papa cruda no sustituye directamente a papa_frita.
- `Scripts/Managers/FrenzyManager.cs:19–32,90–155` y `Scripts/Core/RestaurantBootstrap.cs:418–421` sustentan 160 s abierto sin frenesí y 35 s activo, oro ×2, velocidad de cocina ×2 e intervalo de llegada ×0,5. Se modela tiempo continuo sin pausas, con `t módulo 195 ≥ 160`. La activación reinicia los contadores. Con +18 por satisfecho se necesitan 6 para alcanzar 100 antes del disparo periódico, algo que no ocurre con estas cadencias. En la primera columna se duplican los pagos 3, 6, 13, 16, 19, 26, 29, 32, 39, 42, 45, 52, 55 y 58. Bastan unos segundos de desfase para cambiar el resultado. Si ningún pago recibe el multiplicador, la misma carta de 60 deja **360.207** con tutorial y **345.207** sin él ni misiones. En este último caso Huerto se alcanza en el pago 33 con 300.476.
- El escenario reserva cero para propinas como prueba conservadora. Para aislar el efecto de una mejor atención, si las 60 comandas fueran manuales el +10% añadiría 15.500 antes del frenesí y 19.070 con esas ventanas. Con satisfacción superior a 60% en todas y cliente normal, la propina aleatoria esperada añadiría otros 9.535 incluyendo frenesí. No se suman estos importes al cuadro.

### Libro de caja del escenario de 60 cobros

Saldos acumulados con tutorial, antes de expansión. El bono de maestría se calcula por plato, antes de duplicar el pago. La tercera venta de cada receta concede su estrella después del cobro, de modo que el +5% se aplica a las vueltas 4 y 5. El redondeo individual explica 1.551 por vuelta bonificada. La XP incluye los 25 del tutorial.

| min:s | Pagos | Carta | Maestría | Frenesí extra | Gasto | Saldo | XP | Nivel | Estrellas |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 2:57 | 3 | 3.650 | 0 | 900 | 1.464 | 268.086 | 128 | 1 | 0 |
| 3:57 | 4 | 5.850 | 0 | 900 | 2.364 | 269.386 | 183 | 2 | 0 |
| 11:57 | 12 | 31.000 | 0 | 1.850 | 12.579 | 285.271 | 582 | 2 | 0 |
| 12:57 | 13 | 32.400 | 0 | 3.250 | 13.130 | 287.520 | 625 | 3 | 0 |
| 18:57 | 19 | 48.500 | 0 | 10.750 | 19.682 | 304.568 | 886 | 3 | 0 |
| 23:57 | 24 | 62.000 | 0 | 10.750 | 25.158 | 312.592 | 1.139 | 3 | 0 |
| 24:57 | 25 | 63.400 | 0 | 10.750 | 25.709 | 313.441 | 1.182 | 3 | 1 |
| 28:57 | 29 | 73.250 | 0 | 17.500 | 29.710 | 326.040 | 1.357 | 4 | 5 |
| 29:57 | 30 | 74.200 | 0 | 17.500 | 30.098 | 326.602 | 1.390 | 4 | 6 |
| 35:57 | 36 | 93.000 | 0 | 19.400 | 37.737 | 339.663 | 1.696 | 4 | 12 |
| 44:57 | 45 | 115.950 | 1.149 | 25.071 | 47.053 | 360.117 | 2.097 | 4 | 12 |
| 47:57 | 48 | 124.000 | 1.551 | 25.071 | 50.316 | 365.306 | 2.272 | 4 | 12 |
| 51:57 | 52 | 129.850 | 1.844 | 27.381 | 52.680 | 371.395 | 2.435 | 5 | 12 |
| 59:57 | 60 | 155.000 | 3.102 | 36.516 | 62.895 | 396.723 | 2.848 | 5 | 12 |

## 2. Capital, personal e inversión

`Scripts/Economy/ChileEconomyPrices.cs:17,337–368,407–408` aplica el catálogo CLP antes de cargar escena. `Scripts/Save/SaveManager.cs:506–513,1225–1231` inicia con 250.000 y reputación 10. La migración de saldos antiguos solo se aplica una vez. No hay reposición automática de 250.000 al recargar una partida actual.

**Ayudante.** El saldo alcanza desde el inicio incluso para el cargo de referencia de 29.300 de WorkerSO. En la ruta examinada el gasto efectivo es **0 de incorporación y 0 de sueldo periódico identificado**. `Scripts/Managers/CustomerManager.cs:333–345` cuenta satisfechos y `Scenes/02_Restaurant.unity:14752` pide 3 para la invitación. `Scripts/UI/StaffMenuUI.cs:404` llama a `UI/HelperIntroDialogUI.cs:467–485` dentro de Scripts. Se valida candidato, atuendo, identidad distinta al jugador y que no sea cliente activo, se guarda y reconcilia sin cobro. Los 3 clientes disparan el diálogo, no constituyen un bloqueo en TryHireHelper. No se encontró nómina en WorkerManager. No se atribuye productividad adicional al ayudante.

**Expansiones.** Datos de `Resources/Expansions/<ID>.asset`, campos costGold, requiredRestaurantLevel, requiredMasteryStars y rewardXP. Precios efectivos en ExpansionPrices, `ChileEconomyPrices.cs`. Validación y pago en `Scripts/Managers/ExpansionManager.cs:91–137,179–198`. Cada fila es una alternativa como primera compra, sin otras inversiones.

| ID | Asset → CLP | Nivel | Estrellas | XP al comprar | Primer momento con 60 pagos | Caja tras comprar en ese instante |
|---|---:|---:|---:|---:|---|---:|
| exp_crops | 30.000 → 300.000 | 2 | 1 | 100 | 24:57 | 13.441 |
| exp_crafting | 22.030 → 220.300 | 4 | 6 | 150 | 29:57 | 106.302 |
| exp_terrace | 35.910 → 359.100 | 2 | 1 | 60 | 44:57 | 1.017 |
| exp_kitchen | 47.630 → 476.300 | 2 | 2 | 80 | Venta desactivada | — |
| exp_market | 55.160 → 551.600 | 5 | 12 | 250 | Faltan 154.877 al cierre | — |

`Scripts/Building/ExpansionCatalogGate.cs:18` fija KitchenExpansionSellable en false. Taller es el más barato y ya hay efectivo para él al inicio, pero exige 6 estrellas. Huerto necesita 50.000 adicionales, cubiertos en el pago 19 (18:57). Hasta el 25 ninguna receta lleva tres ventas. Si se concentra la demanda, la estrella puede llegar en el pago 3. Con variedad extrema el plazo cambia. Ninguna pareja de expansiones cabe en 396.723, pues las dos menores suman 520.300.

## 3. Ritmo, paciencia y progresión

| Nivel actual | XP para subir | Acumulada al entrar | Entrada con 60 cobros | Entrada con 30 cobros |
|---|---:|---:|---|---|
| 1 | 180 | 0 | Inicio | Inicio |
| 2 | 415 | 180 | 3:57 | 7:57 |
| 3 | 720 | 595 | 12:57 | 25:57 |
| 4 | 1.095 | 1.315 | 28:57 | 57:57 |
| 5 | 1.540 | 2.410 | 51:57 | Fuera de la hora |

- `Scripts/Progression/ProgressionManager.cs:45–86` consume 180 + 200(n−1) + 35(n−1)² XP por nivel y conserva el excedente. El nivel 6 comienza en 3.950. El escenario principal acaba con **438/1.540**. `Scripts/Customers/CustomerController.cs:1694–1778` suma XP de receta más maestría redondeada y bonusXP del cliente al pagar. No se duplicó la XP al cocinar. `Scripts/Cooking/CookingStation.cs:316–324` premia recoger un insumo elaborado, operación distinta.
- `Scripts/Managers/RecipeMasteryManager.cs:41,156–162,247–281,300–335` da estrellas por 3, 8, 15, 25 y 40 servicios de la misma receta. Desde una estrella, +5% en moneda y XP de receta. Desde cuatro, +10% de propina con satisfacción >50%. Para el temporizador, `Cooking/CookingRules.cs` y `Managers/RecipeManager.cs:194–218` bajo Scripts usan lotes completados, con −5%, −10% y −15% en 3, 8 y 20. Los tiempos tabulados son los nominales sin aceleración.
- `Scenes/02_Restaurant.unity:14745–14752` y `Scripts/Managers/CustomerManager.cs:366–414,520–534` dan 3 s iniciales, intentos cada 8–18 s antes de ajustes, máximo 2 durante los primeros 30 s y máximo 2 simultáneos en N1–2, luego 5. Hace falta estar abierto y tener mesa. En desayuno, con reputación 10, el intervalo medio inicial es 13 × (1 − 10 × 0,004) = 12,48 s, primer intento medio a los 15,48 s. No equivale a una venta cada 12,48 s. El tope al subir de nivel pasa de 2 a 5 precisamente cuando el jugador aún aprende.
- `Scripts/Managers/WorldClockManager.cs:27–37,169–180` fija por defecto 1.200 s por día, tres ciclos por hora sin pausas, flujo 0,3 de madrugada, 1 al desayuno y 1,5 al almuerzo. El intervalo se multiplica por el inverso del flujo limitado a 0,5–2,5 y por reputación limitada a 0,55–1,15. La demanda y la disponibilidad de plazas fluctúan.
- `Scripts/Customers/CustomerController.cs:65–76,1408–1414,1878–1898` usa el mayor entre paciencia base y preparación estimada +18 s. `Scripts/Cooking/RecipePreparationTime.cs` recorre la cadena, con lavado de 3 s y descongelación de 8 s cuando corresponde. Solo al detectar el pedido en curso el desgaste se multiplica por 0,6. `Scripts/Environment/DayPhaseSchedule.cs:53–60` aplica ×1,15 al almuerzo, ×1,10 en cena y ×0,90 de 15 a 18 h. Por ejemplo, 10 s cocinando y 15 s de espera ordinaria consumen 21 s neutros o 24,15 s al almuerzo. Sobre 60 s, el segundo caso deja 59,75%, ya fuera de la propina aleatoria. Sobre 30 s queda un margen de 5,85 s de paciencia si no se amplió la base.
- `Resources/Customers/cust_normal.asset` y `cust_impatient.asset` tienen 60/30 s, +15/+20 XP, probabilidad 0,50/0,35 y multiplicador 1/0,8 en N1. `CustomerController.cs:1599–1717` usa, con satisfacción >60%, 10% de carta × multiplicador si pasa la tirada. Para un completo de 1.400 son 140 o 112 y esperanzas condicionales 70 o 39,2. Una comanda manual suma 140. La mayonesa de categoría 6 puede aportar otros 210 con satisfacción >50% y sin aderezo aplicado aparte. Hay además grupo (+2% si hubo propina base), música y otros modificadores. `Scripts/Economy/EconomyManager.cs:265–294` acredita el pago desglosado una vez.

## 4. Problemas y vías de recuperación

| Severidad | Hallazgo | Evidencia e impacto |
|---|---|---|
| Alta, condicional | Se puede gastar el último peso | ExpansionManager compara solo con costGold. BuildManager.cs:863–868 hace lo mismo al construir. En el pago 45, Terraza deja 1.017 y el siguiente sushi cuesta 1.375. Faltan 358 si la despensa está vacía. RecipeManager.cs:317–338 considera estación o plato listo, sin exigir stock. CookingStation.cs:263–300 sí exige insumos. La diferencia permite pedidos imposibles de atender en ese momento. |
| Alta | El envío de un plato puede destruir su margen | Paquete cuesta 1.500 y tarda 120 s reales. En N1 pierden 15 de 20 y en N1–5 pierden 26 de 39 sin propina. Un completo pasa de +849 en Directo a −540 por Paquete individual. Pedir cinco ingredientes en cinco envíos separados costaría 440 + 7.500. |
| Media | La progresión narrativa puede detenerse pese a tener nivel suficiente | story_04_huerta exige 4 tomates cosechados y Huerto, story_09_ampliar exige Terraza. Ambas compras suman 659.100, 262.377 por encima de la caja principal antes de recompensas. No es necesario completar la historia para llegar a N5. |
| Media | Objetivos de venta desordenados | `Resources/Quests/Daily/daily_02_earn_5000.asset` indica 5.000 en descripción, pista y cantidad. `ChileEconomyPrices.cs:392–403` eleva EarnCoins inferiores a 15.000 a 25.000, sin corregir esas dos cadenas. La diaria N4 daily_11_earn_15000 queda en 15.000. En esta secuencia las ventas de carta pasan 5.000 en el pago 4 y 25.000 en el 10. El progreso real depende de la activación y del total acreditado. |
| Media | Historias de restaurante con nivel nominal engañoso | En `Resources/Quests/HistoriasRestaurante/`, quest_hist_01 y 07 apuntan a humitas N10, 04 y 10 a empanada_pino N6, 05 y 11 a cazuela_pollo N8. Son inaccesibles en N1–5. GetArcRequiredLevel eleva el mínimo y CanPreviewLevelLockedArc evita anticiparlas. No se identificó un bloqueo obligatorio por estas fichas. |
| Media | Pérdida de clientes al crecer | Al pasar de 2 a 5 plazas simultáneas, dos pedidos seguidos de strawberry_cake en un horno suman 44 s nominales antes de desplazamientos. El segundo no recibe automáticamente el descuento de paciencia por el trabajo del primero. Perder un cliente puede restar reputación y dejar insumos ya consumidos sin ingreso. |
| Baja | Diferencias entre configuración y gasto real | El precio de alta de 29.300 no se cobra en la selección de amigos. Hay seis recetas N1 ligadas a aparatos ausentes del plano inicial. Comprar los cuatro cuesta 178.000 y deja 72.000 antes de operar. Para servir los otros 14 no hace falta esa inversión. |

**¿Existe una salida si falta dinero?** Con cero efectivo, cero suministros utilizables, sin platos preparados, sin premios cobrables y sin muebles prescindibles, no encontré una fuente garantizada que reponga ingredientes en el circuito de servicio. Es un riesgo condicionado, no una prueba de bloqueo irreversible en cualquier partida. Antes de llegar ahí se pueden cobrar recompensas pendientes, reclamar paquetes o vender equipo libre. `Scripts/Building/BuildManager.cs:954–1009` permite la venta sujeta a ocupación y reservas. Una silla de madera libre recupera 9.450, suficiente para 17 completos en Directo (9.367). Desprenderse de la última mesa, asiento o estación útil compromete la recuperación. `Scripts/UI/ServiceRecoveryPresenter.cs:274–314` contempla comprar, sustituir, postergar o avisar, sin demostrar abastecimiento gratuito. El tutorial y el paquete inicial son finitos.

**Comprobación de misiones.** Fuentes en `Scripts/Managers/QuestManager.cs` y archivos de `Resources/Quests/`.

- story_01_abrir requiere 3 servicios tras habilitarse, story_02_completo cocinar 3 completos. El bloqueo del tutorial y los prerrequisitos (759–798) impiden contar automáticamente los primeros 3 pagos para ambas metas y el ayudante. Las recompensas requieren cobro. ChileEconomyPrices.cs:22–28,224–286 aplica bandas de 8.000–20.000 para diarias, 10.000–30.000 de comerciante y 15.000–45.000 de historia según clasificación. No presupuesté ese ingreso.
- story_03_elena pide iniciar quest_elena_01. Esta última pide reunir 3 ing_lettuce. Con ciudad bloqueada, `Scripts/UI/PhoneUIController.Missions.cs:515–541,635–648` ofrece encargos por teléfono. La lechuga cuesta 100 cada una, 375 las tres en Directo. La tienda indexa también recetas ocultas, como burger, y entrega lechuga fresca. `PhoneShopService.cs:346–347,565–571` notifica la entrega. Si la ciudad se habilita, el canal remoto de ofertas deja de operar y aceptar nuevas misiones de comerciante podría requerir salir del restaurante.
- story_04_huerta y las diarias de cosecha se filtran hasta comprar Huerto (782–798,1651). Comprar tomates no equivale a cosechar. `Resources/Crops/crop_tomate.asset` indica 5 por cosecha en 75 s, nivel 1. La semilla pasa de 14 a 300 por el mínimo de ChileEconomyPrices.cs:355–359. Una cosecha cubre 4 si hay parcela disponible. En una partida que excluya cultivar, esa historia queda pendiente. Las expansiones ya compradas se reconocen retroactivamente (1754–1758).
- Para las historias de experimentación con receta automática, QuestManager.cs:541–546,1211–1243 admite cocinar y entregar. quest_hist_06 se anuncia en N3 pero churrasco_italiano requiere N4. En quest_hist_01 y 02 el merchantID está vacío y parentArcID es historias_restaurante. GetArcQuestsOrdered devuelve lista vacía para ese merchantID (386–403,566–577). No se debe inferir una cadena obligatoria solo por la numeración. quest_hist_02 no tiene prerrequisitos y prep_cocer_ing_choclo es N1.
- Las dobladitas N2 requieren una estrella de pan_amasado, o sea 3 servicios. El dulce de papaya N5 tiene discoveryMode 1 y no entra automáticamente. El horno industrial inicial cubre Horno, aunque la recompra del industrial figure N3. La ausencia del horno a leña no bloquea pan o pizza.

## 5. Cinco ajustes para decisión del dueño

1. **Proteger 10.000 de caja operativa** al confirmar expansión o mobiliario cuando falten ingredientes. Cubren cuatro reposiciones del plato más caro del cuadro (4 × 2.188 = 8.752). Huerto seguiría disponible a los 24:57. Terraza tendría que esperar a reunir 369.100.
2. **Ofrecer rescate en especie** si la caja baja de 363 y no queda plato viable, stock ni premio. Dar 1 flour_con_polvo y 1 leche con una comanda garantizada de pan amasado de 900 si existe horno. Limitar a 1 rescate por día de juego y descontar 363 del cobro. Quedan 537 para continuar. Prever restauración de equipo mínimo si tampoco queda estación.
3. **Mostrar comparación automática del carrito** cuando Paquete cueste más que Directo. Destacar el total menor y el tiempo de 120 s. Para un completo, mostrar 551 frente a 1.940. Mantener ambas modalidades y avisar del umbral aproximado de 6.000 de subtotal.
4. **Escalonar los clientes simultáneos** a 2/2/3/4/5 en N1–5, conservando ×0,6 para cocina activa. Medir abandonos y cobros en el salto a N3 antes de modificar paciencia o XP.
5. **Conservar la meta N1 de 5.000 para daily_02** y la de 15.000 para daily_11, excluyendo la primera del reajuste a 25.000. Mostrar la cantidad efectiva en pista y descripción. Permitiría una primera recompensa de ventas antes de comprometer capital en expansiones.

Ningún ajuste se aplicó. Los umbrales propuestos son decisiones de diseño, no datos observados.

## Anexo A. Margen de cada plato

Cada fila identifica `Resources/Recipes/rec_<plato>.asset`. Se cruzaron requiredIngredients y amount con los GUID de `Resources/Ingredients/*.asset.meta`. Los nombres omiten ing_. N es unlockLevel, s es cookTimeSeconds del paso final, XP es experienceReward de la receta, YAML es sellPrice guardado. Venta es el precio aplicado antes de bonos. Base suma los insumos comprables, D es el costo Directo para una ración, MD = Venta − D y MP = Venta − Base − 1.500 para **un solo carrito por ración**. Son márgenes de contribución sin inversión, merma ni propina.

| N | Plato | Estación | Compra para una porción | s | XP | YAML | Venta | Base | D | MD | MP |
|---:|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | bebida_frutilla | Juguera | strawberry ×2, leche | 6 | 20 | 130 | 1.300 | 430 | 538 | 762 | -630 |
| 1 | bebida_mandarina | Juguera | orange ×2 | 6 | 20 | 75 | 750 | 240 | 300 | 450 | -990 |
| 1 | bebida_manzana | Juguera | apple ×2 | 6 | 20 | 75 | 750 | 240 | 300 | 450 | -990 |
| 1 | cafe | Cafetera | agua_potable, cafe_molido | 10 | 10 | 105 | 1.050 | 340 | 425 | 625 | -790 |
| 1 | completo_italiano | Parrilla | bread, vienesa_cocida, palta_molida, tomate_picado, mayonesa | 10 | 28 | 140 | 1.400 | 440 | 551 | 849 | -540 |
| 1 | ensalada_chilena | Gas | tomate_picado ×2, cebolla_picada | 8 | 18 | 95 | 950 | 310 | 388 | 562 | -860 |
| 1 | fries | Freidora | papa_frita ×2, ketchup | 8 | 15 | 135 | 1.350 | 440 | 550 | 800 | -590 |
| 1 | hallulla | Horno | flour, leche | 9 | 14 | 90 | 900 | 290 | 363 | 537 | -890 |
| 1 | lemon_pie | Horno | dough, lemon ×3, egg | 16 | 32 | 180 | 1.800 | 580 | 725 | 1.075 | -280 |
| 1 | pan_amasado | Horno | flour_con_polvo, leche | 10 | 15 | 90 | 900 | 290 | 363 | 537 | -890 |
| 1 | pizza | Horno | dough, sauce, cheese ×2 | 20 | 40 | 220 | 2.200 | 720 | 900 | 1.300 | -20 |
| 1 | queque_chocolate | Horno | mezcla_chocolate | 20 | 20 | 130 | 1.300 | 420 | 525 | 775 | -620 |
| 1 | ramen | Gas | cerdo_asado, huevo_cocido, fideos_ramen, caldo | 16 | 38 | 530 | 5.300 | 1.730 | 2.163 | 3.137 | 2.070 |
| 1 | steak | Parrilla | vacuno_asado ×2, papa_asada | 16 | 45 | 540 | 5.400 | 1.750 | 2.188 | 3.212 | 2.150 |
| 1 | strawberry_cake | Horno | dough, strawberry ×3, cheese, leche | 22 | 50 | 285 | 2.850 | 930 | 1.163 | 1.687 | 420 |
| 1 | sushi | Gas | salmon, arroz, nori | 15 | 42 | 340 | 3.400 | 1.100 | 1.375 | 2.025 | 800 |
| 1 | tacos | Parrilla | tortilla, vacuno_asado, cheese | 14 | 30 | 355 | 3.550 | 1.160 | 1.450 | 2.100 | 890 |
| 1 | te | Hervidor | agua_potable, te_seco | 5 | 10 | 70 | 700 | 260 | 325 | 375 | -1.060 |
| 1 | tostadas | Tostadora | bread | 8 | 10 | 25 | 250 | 80 | 100 | 150 | -1.330 |
| 1 | waffle | Gas | dough, strawberry, banana, leche | 10 | 24 | 190 | 1.900 | 610 | 763 | 1.137 | -210 |
| 2 | as_italiano | Parrilla | bread, vacuno_frito, palta_molida, tomate_picado, mayonesa | 11 | 32 | 305 | 3.050 | 990 | 1.238 | 1.812 | 560 |
| 2 | completo_completo | Parrilla | bread, vienesa_cocida, tomate_picado, chucrut, mayonesa | 10 | 29 | 140 | 1.400 | 420 | 526 | 874 | -520 |
| 2 | dobladitas | Horno | flour_con_polvo, leche | 9 | 16 | 90 | 900 | 290 | 363 | 537 | -890 |
| 2 | pebre | Gas | tomate_picado, cebolla_picada, aji_chileno | 7 | 16 | 110 | 1.100 | 350 | 438 | 662 | -750 |
| 3 | ave_palta | Gas | bread, pollo_desmenuzado, palta_molida, mayonesa | 9 | 30 | 195 | 1.950 | 630 | 788 | 1.162 | -180 |
| 3 | barros_jarpa | Parrilla | bread, cerdo_cocido, cheese ×2 | 8 | 28 | 285 | 2.850 | 920 | 1.150 | 1.700 | 430 |
| 3 | completo_dinamico | Parrilla | bread, vienesa_cocida, palta_molida, tomate_picado, chucrut, mayonesa | 11 | 30 | 150 | 1.500 | 520 | 651 | 849 | -520 |
| 3 | sopaipillas | Freidora | flour_con_polvo, zapallo_lavado | 8 | 18 | 80 | 800 | 260 | 325 | 475 | -960 |
| 3 | sopaipillas_pasadas | Gas | flour_con_polvo, zapallo_lavado, chancaca | 12 | 26 | 115 | 1.150 | 380 | 475 | 675 | -730 |
| 4 | arroz_con_leche | Gas | arroz, leche ×2, azucar | 12 | 30 | 185 | 1.850 | 600 | 750 | 1.100 | -250 |
| 4 | barros_luco | Parrilla | bread, vacuno_asado, cheese ×2 | 10 | 33 | 370 | 3.700 | 1.200 | 1.500 | 2.200 | 1.000 |
| 4 | chacarero | Parrilla | bread, vacuno_asado, porotos, tomate_picado, aji_chileno | 13 | 36 | 410 | 4.100 | 1.340 | 1.675 | 2.425 | 1.260 |
| 4 | churrasco_italiano | Parrilla | bread, vacuno_asado, palta_molida, tomate_picado, mayonesa | 12 | 35 | 335 | 3.350 | 1.090 | 1.363 | 1.987 | 760 |
| 5 | dulce_papaya_elqui | Gas | papaya_entera, azucar, agua_potable, lemon | 9 | 28 | 285 | 2.850 | 920 | 1.150 | 1.700 | 430 |
| 5 | empanada_queso | Freidora | masa_amasada, cheese ×2 | 10 | 30 | 205 | 2.050 | 670 | 838 | 1.212 | -120 |
| 5 | leche_asada | Horno | leche ×2, egg ×2, azucar | 15 | 36 | 165 | 1.650 | 540 | 675 | 975 | -390 |
| 5 | lomito_italiano | Parrilla | bread, cerdo_asado, palta_molida, tomate_picado, mayonesa | 12 | 35 | 290 | 2.900 | 940 | 1.176 | 1.724 | 460 |
| 5 | mote_huesillos | Gas | mote, huesillo | 11 | 30 | 100 | 1.000 | 320 | 400 | 600 | -820 |
| 5 | pollo_frito | Freidora | pollo_frito, papa_frita | 13 | 42 | 225 | 2.250 | 730 | 913 | 1.337 | 20 |

- `Scripts/Economy/ChileEconomyPrices.cs:58–171,308–348` resuelve el precio de cada insumo comprable y deja intactos los de buyPrice 0. La venta es el máximo entre DishMenuPrices y el redondeo hacia arriba a centenas de `entero(costo inmediato × 17 / 10) + 40`. El piso usa las referencias inmediatas de la receta, sin envío ni desglose recursivo de elaborados. La tabla sí desglosa los insumos obligatorios de costo cero. Ejemplo del completo, 80 + 150 + 100 + 60 + 50 = 440. Piso 800, carta 1.400, Directo 100 + 188 + 125 + 75 + 63 = 551. Margen 849, equivalente al 60,64% de venta.
- Para té, `Resources/CraftingRecipes/craft_hervir_agua.asset` cambia 1 agua_potable por 1 agua_hervida en 6 s, luego craft_te tarda 5 s. Total 11 s. Para dulce de papaya, `Resources/Recipes/prep_partir_papaya.asset`, prep_cortar_papaya y prep_almibar_papaya producen 1 unidad por paso en 4 + 5 + 12 s. Con los 9 s finales son 30 s. Los demás intermedios se cotizan ya procesados si son comprables. Para zapallo_lavado se debe prever descongelación, pues ing_zapallo_congelado.asset apunta de vuelta al lavado.
- `Scripts/Managers/RecipeManager.cs:124–165,317–350` filtra por desbloqueo, equipo o plato listo. `Scripts/Cooking/ProductionContracts.cs:9–38` admite horno industrial y deriva bebidas y tostadas a aparatos de elaboración. Se contrastaron craft_bebida_frutilla, craft_bebida_mandarina, craft_bebida_manzana, craft_cafe, craft_te y craft_tostadas en Resources/CraftingRecipes. El plano inicial no incluye juguera, cafetera, hervidor ni tostadora. `Scripts/Cooking/KitchenEquipment.cs:32–46` otorga utensilios completos reutilizables.
- Fuera del denominador por hiddenInV1 = 1, aunque tienen precio teórico, quedan los siguientes assets de Recipes. En orden venta / Directo / margen, rec_apple_pie N1 1.700 / 700 / 1.000, rec_burger N1 3.650 / 1.488 / 2.162, rec_hotdog N1 1.500 / 600 / 900 y rec_mote_con_huesillos N5 1.000 / 400 / 600. El ID visible de mote es rec_mote_huesillos. Las preparaciones con outputIngredient no son ventas.

## Anexo B. Catálogo telefónico usado en el cálculo

Precios por unidad de los 48 insumos necesarios para el anexo A. Cada ID identifica `Resources/Ingredients/ing_<ID>.asset`. Nivel y YAML son unlockLevel y buyPrice. Base proviene de IngredientUnitPrices. D1 es la compra Directo de una unidad.

| ID | Nivel | YAML | Base | D1 |
|---|---:|---:|---:|---:|
| agua_potable | 1 | 4 | 40 | 50 |
| aji_chileno | 1 | 10 | 100 | 125 |
| apple | 1 | 12 | 120 | 150 |
| arroz | 1 | 22 | 220 | 275 |
| azucar | 1 | 8 | 80 | 100 |
| banana | 1 | 12 | 120 | 150 |
| bread | 1 | 8 | 80 | 100 |
| cafe_molido | 1 | 30 | 300 | 375 |
| caldo | 1 | 50 | 500 | 625 |
| cebolla_picada | 1 | 19 | 190 | 238 |
| cerdo_asado | 1 | 65 | 650 | 813 |
| cerdo_cocido | 1 | 52 | 520 | 650 |
| chancaca | 1 | 12 | 120 | 150 |
| cheese | 1 | 16 | 160 | 200 |
| chucrut | 1 | 8 | 80 | 100 |
| dough | 1 | 20 | 200 | 250 |
| egg | 1 | 8 | 80 | 100 |
| fideos_ramen | 1 | 30 | 300 | 375 |
| flour | 1 | 14 | 140 | 175 |
| flour_con_polvo | 1 | 14 | 140 | 175 |
| huesillo | 1 | 20 | 200 | 250 |
| huevo_cocido | 1 | 28 | 280 | 350 |
| ketchup | 1 | 8 | 80 | 100 |
| leche | 1 | 15 | 150 | 188 |
| lemon | 1 | 10 | 100 | 125 |
| masa_amasada | 1 | 35 | 350 | 438 |
| mayonesa | 1 | 5 | 50 | 63 |
| mezcla_chocolate | 1 | 42 | 420 | 525 |
| mote | 1 | 12 | 120 | 150 |
| nori | 1 | 18 | 180 | 225 |
| orange | 1 | 12 | 120 | 150 |
| palta_molida | 1 | 10 | 100 | 125 |
| papa_asada | 1 | 15 | 150 | 188 |
| papa_frita | 1 | 18 | 180 | 225 |
| papaya_entera | 4 | 70 | 700 | 875 |
| pollo_desmenuzado | 1 | 40 | 400 | 500 |
| pollo_frito | 1 | 55 | 550 | 688 |
| porotos | 1 | 30 | 300 | 375 |
| salmon | 1 | 70 | 700 | 875 |
| sauce | 1 | 20 | 200 | 250 |
| strawberry | 1 | 14 | 140 | 175 |
| te_seco | 1 | 22 | 220 | 275 |
| tomate_picado | 1 | 6 | 60 | 75 |
| tortilla | 1 | 20 | 200 | 250 |
| vacuno_asado | 1 | 80 | 800 | 1.000 |
| vacuno_frito | 1 | 70 | 700 | 875 |
| vienesa_cocida | 1 | 15 | 150 | 188 |
| zapallo_lavado | 1 | 12 | 120 | 150 |

`Scripts/Phone/PhoneShopModels.cs:58–89` establece máximo 20 por línea, Directo +25% redondeado al entero superior **por línea**, y Paquete **+1.500**, con 120 segundos reales. El +5 indicado en AGENTS.md no coincide con la constante ParcelFlatFee. `Scripts/Phone/PhoneShopService.cs:68–122,170–183,211–246,280–317,408–428` valida compra y nivel, resuelve la variante de entrega y cobra el envío una sola vez por carrito. `Scripts/Phone/PhoneMerchantPricing.cs` aplica primero milagros y luego relación comercial. No se descontó ninguno.

En carritos de subtotal 6.000, un 25% exacto iguala el porte de 1.500. Con redondeos por línea se puede empatar algo antes. Para 14 completos en un solo pedido, 14 × 440 = 6.160. Directo cuesta 7.700 y Paquete 7.660. El ahorro es de 40 si se usa todo. Para una ración el sobrecosto del Paquete frente a Directo es 1.389. Los 120 s de espera exceden la paciencia base de todos los perfiles examinados. Conviene planificar los pedidos agrupados antes de atender.

## Anexo C. Reposición de mobiliario y estaciones

Selección de comedor, cocina y parcela. Cada ID identifica `Resources/Furniture/<ID>.asset`. Nivel y YAML corresponden a unlockLevel y cost. Precio y reventa salen de FurniturePrices y GetFurniturePrice en `Scripts/Economy/ChileEconomyPrices.cs:288–305,349–353`. La reventa de catálogo es la mitad en estas filas. Los requisitos de expansión y colocación pueden limitar la disponibilidad incluso al alcanzar el nivel.

| ID | Nivel | YAML | Precio CLP | Reventa |
|---|---:|---:|---:|---:|
| chair_wood | 1 | 1.890 | 18.900 | 9.450 |
| counter_delivery | 1 | 8.130 | 36.000 | 18.000 |
| crop_plot | 1 | 2.930 | 29.000 | 14.500 |
| grill_01 | 1 | 20.170 | 100.000 | 50.000 |
| kitchen_worktop | 1 | 8.130 | 36.000 | 18.000 |
| station_batidora | 1 | 5.210 | 36.000 | 18.000 |
| station_cafetera | 1 | 11.710 | 90.000 | 45.000 |
| station_congelador | 2 | 31.510 | 100.000 | 50.000 |
| station_fregadero | 1 | 15.940 | 95.000 | 47.500 |
| station_freidora | 1 | 14.640 | 92.000 | 46.000 |
| station_hervidor | 1 | 2.280 | 23.000 | 11.500 |
| station_horno | 1 | 31.890 | 100.000 | 50.000 |
| station_horno_industrial | 3 | 117.100 | 108.000 | 54.000 |
| station_horno_stone | 1 | 53.360 | 105.000 | 52.500 |
| station_juguera | 1 | 5.140 | 36.000 | 18.000 |
| station_marmitadulce | 3 | 10.610 | 36.000 | 18.000 |
| station_mesaamasado | 2 | 8.430 | 36.000 | 18.000 |
| station_microondas | 2 | 8.430 | 36.000 | 18.000 |
| station_molino | 1 | 11.710 | 36.000 | 18.000 |
| station_prensalactea | 2 | 19.050 | 36.000 | 18.000 |
| station_procesador | 3 | 9.150 | 36.000 | 18.000 |
| station_refrigerador | 1 | 35.790 | 105.000 | 52.500 |
| station_tostadora | 1 | 2.930 | 29.000 | 14.500 |
| stove_01 | 1 | 31.240 | 105.000 | 52.500 |
| table_bistro_small | 2 | 3.590 | 36.000 | 18.000 |
| table_dining_white | 3 | 8.710 | 36.000 | 18.000 |
| table_round | 1 | 4.490 | 36.000 | 18.000 |
| table_round_wood | 2 | 5.280 | 36.000 | 18.000 |
| table_terrace_wicker | 1 | 5.530 | 36.000 | 18.000 |
| table_wood | 1 | 5.140 | 36.000 | 18.000 |

`Scripts/Building/BuildManager.cs:207–221,2043–2066,2183–2209` crea la cocina y el comedor de inicio con `KitchenLayoutPlan.cs` y `DiningLayoutPlan.cs`. No se descontó la recompra de lo instalado. Una mesa de madera adicional con dos sillas cuesta 36.000 + 2 × 18.900 = 73.800. A la misma producción dejaría 322.923 antes de expansión, o 22.923 después de Huerto. En los dos primeros niveles añadir mesas no eleva el límite de dos clientes.
