# VDC-ORD-006-DEL - Matriz authored de momentos de comanda (diálogo es-CL)

**Fecha/hora UTC de redacción:** 2026-10-19 06:52 UTC
**Baseline declarada:** `91d471121462fa263889e31c4a6cc24ad090fa3b`
**Tarjeta:** `VDC-ORD-006-DEL` (cubre HU-002, HU-009, HU-010, HU-018)
**Estado:** PROPUESTA DELEGADA (subagente OpenCode - dirección interina); revisión y aceptación PENDIENTES
**Carpeta de escritura:** `Assets/_Projet/Documentation/DesignProposals/VDC-ORD-006/` (única carpeta tocada)

**Alcance.** Este documento es solo contenido authored de diálogo (texto es-CL y reglas de selección). No toca C#, escenas, prefabs, `Resources`, guardado, `_Drop` ni bitácoras, y no ha sido ejecutado en Unity. No reemplaza a `VDC-ORD-007-OC` (catálogo `CustomerDialogueSO` + presentador); la complementa con el corpus y las reglas cuya aceptación exige: "Receta exacta, prioridad historia->arquetipo->general, anti-repeat y avisos 60/30/10 una sola vez". Nada aquí está implementado ni probado.

## 1. Fuentes y verificación

| Fuente | Uso |
|---|---|
| `Assets/_Drop/Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md` | Documento fuente; de su sección 4.1 se derivan los seis eventos y las variables; HU-002/009/010/018 dan los criterios |
| `Assets/_Projet/Documentation/ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md` | Diagnóstico del código real y fila de aceptación de `VDC-ORD-006-DEL` |
| `Assets/_Projet/Documentation/DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md` | Reconciliación MX-02 / VC-E06; evita duplicar "La comanda cuenta una historia" |
| `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md` | Paquete narrativo recién incorporado; se registran acuerdos y conflictos, sin modificarlo |
| Código real (solo lectura) | `CustomerSO`, `CustomerController`, `Table`, `GameEvents`, `WorldClockManager`, `CustomerManager`, `CustomerPartyController`; ver secciones 2, 3 y 5 |
| `Assets/_Projet/Documentation/AI_SESSION_LOG.md` | Solo estilo de fecha; no se escribió en él |

Variables y anclas técnicas **verificadas** en esta pasada:

- `RecipeSO.recipeID`, `RecipeSO.recipeName`, `RecipeSO.icon`, `RecipeSO.finishedDishSprite`.
- `CustomerController.orderedDish`, `CustomerController.currentPatience`, `CustomerController.maxPatience`, `CustomerState.WaitingForFood`; la paciencia resta con `Time.deltaTime` y el registro del pedido llama `assignedTable.RegisterDinerOrder(this, orderedDish)` antes de `GameEvents.TriggerCustomerOrdered`.
- `Table.pendingDinerOrders` (DinerOrderInfo: `customer`, `recipe`, `isServed`, `isDeliveryReserved`, `deliveredDish`), `Table.RegisterDinerOrder`.
- `GameEvents.OnCustomerArrived`, `OnCustomerOrdered`, `OnCustomerServed(object, bool satisfied)`, `OnCustomerLeft`, `OnDishReady`, `OnDishDelivered`, `OnMealIntervalChanged(string)`.
- `WorldClockManager.CurrentIntervalName` y franjas reales de `MealTimeInterval`: Madrugada, Desayuno, Prealmuerzo, Almuerzo, Once, Cena, Noche (`GetIntervalDisplayName` agrega rangos horarios).
- `CustomerArchetype`: Normal, Impaciente, Generoso, Gourmet, VIP, CriticoGastronomico, Turista, Familia, Celebridad, MisionEspecial. Assets `CustomerSO` existentes en `Resources/Customers/`: `cust_normal`, `cust_impatient`, `cust_generous`, `cust_gourmet`, `cust_tourist`, `cust_critic`, `cust_vip`.
- Grupos: `PartyType` (Pareja, Familia, GrupoAmigos) en `CustomerPartyController`; el helper y el retiro grupal vigente se respetan (ADR-ORDER-02).

PENDIENTE_CONFIRMAR (no se inventan campos): etiqueta de mesa para diálogo (no hay campo verificado en `Table.cs`), nombre del jugador (sin fuente verificada), `orderId`/`customerSessionId` durables (el análisis confirma que hoy no existen), consumo en runtime de `CustomerSO.arrivalDialogue/satisfiedDialogue/angryDialogue` (campos verificados; su lectura actual no se verificó), assets para CustomerArchetype Familia/Celebridad/MisionEspecial (valor de enum real, sin asset dedicado verificado), señal de causa de salida para distinguir abandono de salida satisfecha en `OnCustomerLeft`.

## 2. Los seis eventos

El documento fuente los enumera literalmente en su sección 4.1: "con **evento** (`Arrival`, `Order`, `WaitingSoft`, `WaitingUrgent`, `Served`, `LeavingAngry`)". Se usan tal cual; no se propone otra lista.

| Evento | requirementID principal | Disparo | Emisión | Notas |
|---|---|---|---|---|
| `Arrival` | HU-002 | Cliente sentado, antes de decidir; ancla disponible: `OnCustomerArrived` (punto de invocación actual PENDIENTE_CONFIRMAR) | Una vez por aparición | Saludo corto; sin nombrar plato todavía |
| `Order` | HU-002 | Justo después de `RegisterDinerOrder` y de `OnCustomerOrdered` (llamadas verificadas) | Una vez por pedido | Debe nombrar exactamente `{recipeName}`; 1-2 líneas |
| `WaitingSoft` | HU-010, HU-009 | Cruce de ratio 0.60 y cruce de ratio 0.30 (`currentPatience/maxPatience`; detectar cruces, no igualdad) | Una vez por umbral y pedido (dos activaciones) | Tono de consulta, sin presión |
| `WaitingUrgent` | HU-010, HU-009 | Cruce de ratio 0.10 | Una vez por umbral y pedido | Última advertencia antes del abandono |
| `Served` | HU-009, HU-018 | `OnCustomerServed(customer, satisfied=true)` | Una vez por pedido | Si `satisfied=false` (plato incorrecto) no se emite esta matriz |
| `LeavingAngry` | HU-009, HU-010 | Salida con paciencia agotada; requiere causa confirmada (hoy `OnCustomerLeft` también dispara en salidas satisfechas: PENDIENTE_CONFIRMAR la señal) | Una vez por pedido | Sin cobro; no revive el ticket (HU-011) |

Justificación: son los seis momentos con estado propio en el ciclo del comensal (llegar, pedir, dos registros de espera con umbrales distintos, recibir, irse molesto). `WaitingSoft` agrupa los umbrales 60% y 30% y `WaitingUrgent` el 10%, con lo que se conserva "máximo una activación por umbral y pedido" de HU-010 sin crear un séptimo evento. HU-018 no agrega evento: agrega combinaciones de condición (plato, franja) sobre los mismos seis.

## 3. Arquetipos reales y lógica de voz

| Arquetipo (enum verificado) | Asset verificado | Voz (1 línea) |
|---|---|---|
| Normal | `cust_normal` | Cordial y breve; pide y espera sin presión |
| Impaciente | `cust_impatient` | Dice que anda con poco tiempo; consulta seguido, sin groserías |
| Generoso | `cust_generous` | Paciente y agradecido; espera sin apurar (propina alta en el asset) |
| Gourmet | `cust_gourmet` | Atento a la técnica y al punto del plato; mesurado, no dictamina |
| VIP | `cust_vip` ("Celebridad Gourmet") | Expectativas altas; formal, directo, pide claridad |
| CriticoGastronomico | `cust_critic` | Observa y evalúa; describe sin sarcasmo ni sentencia cruel |
| Turista | `cust_tourist` | Recién llegado al valle; comenta el entorno sin afirmar hechos (HU-009) |
| Familia | Sin asset dedicado verificado; grupo vía `PartyType.Familia` | Habla en plural; ordena en secuencia ("el mío primero, después los demás") |
| Celebridad | Sin asset dedicado verificado (PENDIENTE_CONFIRMAR) | Registro formal similar a VIP; activación pendiente de asset/aprobación |
| MisionEspecial | Sin asset dedicado verificado (PENDIENTE_CONFIRMAR) | Sin historia activa hereda Normal; con historia activa manda la línea de la historia |

## 4. Matriz authored es-CL (tres variantes por arquetipo y evento)

Reglas comunes a toda la matriz: 1-2 líneas máximo; es-CL natural; sin humor forzado; el único plato nombrable es `{recipeName}` del pedido vigente; nunca prometer tiempo exacto, premios ni memoria individual; prioridad `historia -> arquetipo -> general`.

### 4.1 `Arrival`

Condición: cliente recién sentado. Variables: ninguna obligatoria. Prioridad: si hay línea de historia activa, reemplaza la de arquetipo.

- **Normal:** «Buenas, ya me acomodé.» / «Qué lindo se ve el local.» / «Buenas tardes, vengo a almorzar.»
- **Impaciente:** «Buenas, ando con poco tiempo.» / «Hola, vengo apurado; atiéndanme cuando puedan.» / «Buenas, llegué justo al mediodía.»
- **Generoso:** «Buenas, qué bien huele por aquí.» / «Con calma no más, yo espero.» / «Qué acogedor el lugar; gracias.»
- **Gourmet:** «Buenas, vengo con buena disposición.» / «¿Qué se está cocinando hoy, si se puede saber?» / «Buenas, tengo curiosidad por la carta.»
- **VIP:** «Buenas; agradezco un lugar tranquilo.» / «Buenas tardes; espero no interrumpir.» / «Hola; me quedo por aquí, gracias.»
- **CriticoGastronomico:** «Buenas; quiero conocer la carta de hoy.» / «Buenas tardes; vengo a ver el servicio.» / «Hola; me acomodo donde tenga buena vista a la sala.»
- **Turista:** «Hola, recién llegué al valle; ¿hay lugar?» / «Buenas, vi el local desde el paseo y entré.» / «Hola, ando conociendo; me quedo acá.»
- **Familia:** «Buenas, venimos en familia; ¿hay mesa grande?» / «Hola, somos varios; nos acomodamos.» / «Buenas, llegamos todos juntos.»
- **Celebridad:** «Buenas, muchas gracias por recibir.» / «Hola; un momento tranquilo, si se puede.» / «Buenas; paso por el sector y me quedé.»
- **MisionEspecial:** hereda las líneas de `Normal`; con una historia `vdc_story_###` activa manda la línea authored de esa historia (prioridad historia).

### 4.2 `Order`

Condición: registro del pedido completado. Variable obligatoria: `{recipeName}` (dato exacto de `RecipeSO.recipeName`; si llega vacío, el presentador usa `{recipeID}` como respaldo interno). Prioridad: historia -> arquetipo -> general.

- **Normal:** «Buenas, ¿me preparas un {recipeName}?» / «Quiero un {recipeName}, por favor.» / «Me tinca un {recipeName}; eso sí.»
- **Impaciente:** «Un {recipeName}, por favor. Ando con poco tiempo.» / «Dame un {recipeName} y ojalá pronto.» / «Un {recipeName} no más; tengo que volver.»
- **Generoso:** «Con calma: un {recipeName} para mí.» / «Hoy me antojé de un {recipeName}.» / «Un {recipeName}; que salga como ustedes saben.»
- **Gourmet:** «Hoy quisiera probar tu {recipeName}.» / «Me inclino por el {recipeName}; quiero ver el punto.» / «Un {recipeName}; espero que el producto esté a la altura.»
- **VIP:** «Para mí, un {recipeName}; gracias.» / «El {recipeName} me parece bien.» / «Un {recipeName}, por favor; confío en la casa.»
- **CriticoGastronomico:** «Pediré un {recipeName}; veremos qué tal.» / «Un {recipeName}, por favor; es un buen punto de partida.» / «Me interesa el {recipeName} de la carta.»
- **Turista:** «Me recomendaron tu {recipeName}; ¿lo puedo pedir?» / «¿Me haces un {recipeName}? Es mi primera vez acá.» / «Un {recipeName}, por favor; quiero probar algo del valle.»
- **Familia:** «Un {recipeName} para mí; después pedimos los demás.» / «Yo quiero un {recipeName}; mis acompañantes piden aparte.» / «Para empezar, un {recipeName}, por favor.»
- **Celebridad:** «Un {recipeName}, por favor.» / «Me gustaría un {recipeName}; muchas gracias.» / «Será un {recipeName}.»
- **MisionEspecial:** hereda `Normal`; la línea authored de la historia activa la reemplaza.

### 4.3 `WaitingSoft` (cruces 60% y 30%)

Condición: primer cruce hacia abajo de ratio 0.60 y primer cruce de ratio 0.30; una línea por cada umbral, nunca por frame. Variables: `{recipeName}` opcional. Prioridad: historia -> arquetipo -> general.

- **Normal:** «¿Le falta mucho a mi pedido?» / «Solo quería saber cómo va lo mío.» / «Sin apuro; ¿cómo viene todo?»
- **Impaciente:** «Disculpa, ¿cómo va lo mío?» / «¿Ya estará pronto, cierto?» / «Oye, ¿falta mucho todavía?»
- **Generoso:** «Cuando puedan, me cuentan si falta mucho.» / «Sé que están trabajando; era solo por saber.» / «Sin apuro, ¿cómo va todo por allá?»
- **Gourmet:** «Ojalá no se pierda el punto del plato.» / «¿Cómo viene ese {recipeName}?» / «Me imagino que la cocina se toma su tiempo; quedo atento.»
- **VIP:** «¿Alguna novedad con mi pedido?» / «Agradecería una señal de cómo avanza.» / «¿Falta mucho? Gracias por responder.»
- **CriticoGastronomico:** «¿Cómo va mi plato? Es una consulta, no una apuración.» / «Tengo curiosidad por ver el resultado final.» / «¿Ya salió de cocina, o aún está en proceso?»
- **Turista:** «Huele rico; ¿estará pronto?» / «¿Falta mucho? Es que quiero recorrer el valle después.» / «Se siente bien el olor a cocina; acá espero.»
- **Familia:** «¿Falta mucho para los otros platos?» / «¿Nos avisan cuando salgan los siguientes?» / «Seguimos esperando; sin problema.»
- **Celebridad:** «¿Tendrían idea de cuánto falta?» / «Quedo atento; gracias.» / «¿Me avisan, por favor?»
- **MisionEspecial:** hereda `Normal`.

### 4.4 `WaitingUrgent` (cruce 10%)

Condición: primer cruce hacia abajo de ratio 0.10. Variables: `{recipeName}` opcional. Prioridad: historia -> arquetipo -> general. Tono de última advertencia, sin insultos ni amenazas.

- **Normal:** «Disculpen, ¿queda mucho?» / «Ya llevo un rato; ¿podrán pronto?» / «Perdón, pero ¿y mi pedido?»
- **Impaciente:** «Ya, en serio, ¿cuándo estará?» / «Me queda casi nada de tiempo.» / «¿Falta mucho todavía? No alcanzo a más.»
- **Generoso:** «Yo espero, pero ¿me ayudan con una revisión, por favor?» / «Se me está haciendo largo; me avisan si hay novedades.» / «Con todo el cariño: ¿alcanzará a salir?»
- **Gourmet:** «Se está haciendo tarde; ¿el plato alcanza a salir bien?» / «Pregunto con pena: ¿ya viene lo mío?» / «Entiendo la cocina, pero necesito saber si alcanzo.»
- **VIP:** «Les pediré una respuesta pronta, por favor.» / «Esto ya no me acomoda; ¿hay alguien en lo mío?» / «Necesito claridad ahora, por favor.»
- **CriticoGastronomico:** «Estoy al límite de mi tiempo; ¿el servicio avanza?» / «Disculpen, ¿hay algún problema con mi pedido?» / «Me queda poco margen; ¿qué puedo esperar?»
- **Turista:** «Disculpen, ¿me alcanzará a esperar?» / «Ay, si falta mucho me tendré que ir.» / «Ya casi me tengo que retirar; ¿cómo va el pedido?»
- **Familia:** «Ya, por favor; los niños ya no aguantan.» / «¿Por qué tanta demora? Estamos todos esperando.» / «Nos vamos a tener que ir si no sale pronto.»
- **Celebridad:** «¿Me informan, por favor? Ya esperé bastante.» / «Mi tiempo está contado; agradezco una respuesta.» / «Necesito saber si alcanzo a comer.»
- **MisionEspecial:** hereda `Normal`.

### 4.5 `Served` (satisfied=true)

Condición: `OnCustomerServed` con `satisfied=true`. Variables: `{recipeName}` opcional. Si `satisfied=false`, no se emite ninguna línea de esta matriz. Prioridad: historia -> arquetipo -> general.

- **Normal:** «Buena, muchas gracias; se ve rico.» / «Al fin, gracias; se ve espectacular.» / «Bueno, me pongo a comer; gracias.»
- **Impaciente:** «Al fin, gracias.» / «Justo, justo; buena mano.» / «Gracias; alcanzo a comer y me voy.»
- **Generoso:** «Se pasaron; se ve buenazo.» / «Muchas gracias; se nota el cuidado.» / «Qué bien; gracias de verdad.»
- **Gourmet:** «Gracias; esta presentación promete.» / «Se ve cuidado el emplatado; gracias.» / «Bien; probemos si el punto acompaña.»
- **VIP:** «Gracias; se ve a la altura.» / «Muy amable; lo aprecio.» / «Gracias; espero que el sabor acompañe la espera.»
- **CriticoGastronomico:** «Gracias; veremos qué hay detrás de esto.» / «Gracias; observaré cada detalle.» / «De acuerdo; comencemos.»
- **Turista:** «Gracias; se ve muy bien.» / «Gracias, esto se ve más rico de lo que esperaba.» / «Gracias; ahora sí, a comer.»
- **Familia:** «Bien, gracias; ahora los demás.» / «Gracias; pasamos al siguiente pedido.» / «Estupendo; muchas gracias.»
- **Celebridad:** «Gracias; se ve muy bien.» / «Gracias; se agradece la prontitud.» / «Maravilloso; gracias.»
- **MisionEspecial:** hereda `Normal`; la historia activa puede agregar su propio momento (prioridad historia), sin duplicar esta línea.

### 4.6 `LeavingAngry`

Condición: salida con paciencia agotada y causa de abandono confirmada; una vez por pedido; sin cobro ni recompensa. Variables: ninguna obligatoria (no se nombra el plato al irse). Prioridad: historia -> arquetipo -> general.

- **Normal:** «Pucha, tengo que irme; será para otra.» / «No alcancé a esperar; vuelvo otro día.» / «Me voy, lo siento; quedó para después.»
- **Impaciente:** «Ya esperé bastante; hasta luego.» / «No, así no más; me voy.» / «Lo siento, pero mi tiempo no da para más.»
- **Generoso:** «Qué pena, pero me tengo que ir.» / «Otra vez será; gracias de todas formas.» / «No alcanzo; ojalá la próxima.»
- **Gourmet:** «Qué pena, me quedé con las ganas.» / «Una lástima; no alcancé a probarlo.» / «Otra vez será; quería conocer esa cocina.»
- **VIP:** «Me retiro; no era lo que esperaba.» / «Lamentable; tendré que irme.» / «Espero que la próxima ande mejor; hasta luego.»
- **CriticoGastronomico:** «Me retiro; será en otra ocasión.» / «No alcanzo el servicio; hasta luego.» / «Una lástima; me voy sin poder comentar.»
- **Turista:** «Tendré que pasar otro día.» / «Qué pena; me voy con las manos vacías.» / «Me tengo que ir; ojalá a la vuelta sí.»
- **Familia:** «Parece que tendremos que seguir camino.» / «Nos vamos; los niños no dan más.» / «Otra vez será; gracias igual.»
- **Celebridad:** «Me retiro; no era el momento.» / «Una lástima; hasta luego.» / «Prefiero irme; gracias de todas formas.»
- **MisionEspecial:** hereda `Normal`.

### 4.7 Combinaciones de plato y ocasión (HU-018)

Condición: tag de receta, franja de `WorldClockManager` o receta marcada como del día (`WorldClockManager.IsDailySpecial(recipeID)`, verificado). Tres combos relevantes de muestra; el resto queda como extensión authored posterior dentro de esta misma taxonomía.

- **Tag postre + franja Once + `Served`:** «Con la once, se agradece un postre.» / «Buen cierre para la tarde; gracias.» / «Esto le pone el broche a la once.»
- **Receta del día + `Order`:** «Vi que hoy tienen de {recipeName}; me llevo eso.» / «De la recomendación del día, un {recipeName}.» / «Un {recipeName}, que hoy está como especial del día.»
- **Franja Almuerzo + `Arrival`:** «Vengo al almuerzo; ¿qué hay hoy?» / «A esta hora ando por el almuerzo.» / «Justo a la hora de almuerzo; me siento.»

Nota: las líneas de combo no reemplazan la frase de `Order` si esta ya emitió la variante de arquetipo; se usan como variante prioritaria del mismo evento cuando el tag coincide (misma regla de una emisión por evento).

## 5. Variables y plantillas válidas

| Variable | Fuente real verificada | Uso | Reglas |
|---|---|---|---|
| `{recipeName}` | `RecipeSO.recipeName` | Obligatoria en `Order`; opcional en `WaitingSoft/Urgent` y `Served` | Solo el plato del pedido vigente (`orderedDish`); prohibido nombrar otro; si viene vacío, respaldo `{recipeID}`; sanitizar saltos de línea y llaves |
| `{recipeID}` | `RecipeSO.recipeID` | Respaldo interno y QA | No mostrar en juego salvo respaldo de nombre vacío |
| `{franja}` | `WorldClockManager` y `MealTimeInterval` (Madrugada, Desayuno, Prealmuerzo, Almuerzo, Once, Cena, Noche); `OnMealIntervalChanged` como ancla | `Arrival`, `Order`, `Served` | Usar nombre corto; `CurrentIntervalName` incluye rango horario y debe recortarse antes de insertarlo en diálogo |
| etiqueta de mesa | PENDIENTE_CONFIRMAR (sin campo verificado en `Table.cs`) | Ninguno en MVP | No usar en diálogo; la etiqueta de mesa pertenece a la pizarra de comandas (`VDC-ORD-003/010`) |
| nombre del jugador | PENDIENTE_CONFIRMAR (sin fuente verificada) | Ninguno en MVP | No usar hasta que exista fuente real y aprobación |

Reglas de plantilla: solo estas variables; nada de llaves anidadas; texto escapado; longitudes de render acotadas (objetivo <= 120 caracteres por línea); las plantillas no pueden inventar platos, recompensas, tiempos ni eventos.

## 6. Prioridad `historia -> arquetipo -> general`

1. **Historia:** línea tagged a la historia compatible (`historia`/`vdc_story_###`) activa para ese cliente o pedido; gana siempre para ese evento.
2. **Arquetipo:** línea del `CustomerArchetype` del cliente (sección 4).
3. **General:** línea sin tag, reutilizable por cualquier arquetipo.

Si no existe candidato en ningún nivel, el presentador no emite nada: no se genera texto en runtime (regla del documento fuente: diálogos authored, sin IA en runtime). El nivel historia reemplaza la línea del evento, pero no consume el pool de arquetipo/general (se conserva para futuros pedidos). `MisionEspecial` sin historia activa se resuelve en el nivel 2 con las líneas de `Normal`.

## 7. Anti-repeat (reglas concretas)

- **R1 - Una emisión por evento y pedido:** `Arrival` y `Order` una vez por aparición; `Served` y `LeavingAngry` una vez; los umbrales se rigen por R2.
- **R2 - Umbrales 60/30/10 una sola vez:** cada umbral (0.60, 0.30, 0.10) se marca como emitido por pedido y no vuelve a mostrarse. Se detectan cruces, nunca igualdad de floats.
- **R3 - Exclusividad por cliente:** mientras un pedido esté activo, no se repite para ese cliente la misma línea exacta ya emitida en su pedido (exclusión dura de las últimas 2 líneas emitidas de ese cliente).
- **R4 - Rotación por pool:** cada pool evento x arquetipo se recorre en round-robin sin repetición hasta agotarse; al agotarse se rebaraja garantizando que la primera línea del nuevo ciclo no sea la última emitida.
- **R5 - Cooldown global suave:** una misma línea no puede repetirse en dos pedidos distintos dentro de 60 s de juego (ventana simple; si no hay alternativa, se permite la repetición al agotarse el pool).
- **R6 - Anti-ráfaga:** si dos cruces de umbral caen en el mismo frame, se emite solo el más severo (0.10 > 0.30 > 0.60) y los otros se marcan como consumidos: cuentan como notificados, sin avalancha de textos.
- **R7 - Competencia entre eventos en el mismo frame:** gana el evento que corresponda al estado resuelto del pedido. Si el pedido termina (servido o abandono), los avisos de espera pendientes mueren con él; nunca se muestran después. Si dos eventos no terminales compiten (p. ej. `Order` recién emitido y cruce inmediato de 0.60), gana `Order` y el umbral se marca consumido (R2).
- **R8 - Línea de historia vs aviso:** si una línea de historia se emite para el umbral, el aviso queda notificado una sola vez con ese texto (R2 se cumple); no se emite después la línea de arquetipo para el mismo umbral.
- **R9 - Determinismo para pruebas:** la selección usa el índice de rotación con semilla estable (propuesta: índice de asiento + día de partida; `customerSessionId` durable PENDIENTE_CONFIRMAR en el contrato de `VDC-ORD-003-OC`). Los tests de `VDC-ORD-007-OC` pueden fijar semilla y afirmar la línea exacta; la aleatoriedad nunca altera gameplay ni tiempos.

## 8. Revisión de ficción y patrimonio

Prohibido escribir (se rechaza la línea):

- Biografías, familias, oficios o preferencias personales atribuidas a los Friends reales del proyecto; esta matriz no usa sus nombres.
- Personas reales (políticas, artistas, locutores, comerciantes de Vicuña), marcas reales, radios o medios reales.
- Hechos históricos o patrimoniales afirmados como ciertos: la plaza y el valle son ambientación, tal como fija el paquete de 40 historias ("no se afirma que haya comercios reales ni que la trama describe hechos históricos de Vicuña").
- Promesas de memoria individual (HU-018: evitar promesas de memoria si no se guarda la relación), tiempos exactos de espera, descuentos, premios, ingredientes o recetas inexistentes.
- Nombres de platos distintos al pedido vigente (HU-002) o platos que no existan como `RecipeSO`.

Clasificación: todas las líneas de esta matriz son `FICTION` (personajes ficticios del juego). Ninguna es `DOCUMENTED`; si dirección pide contenido patrimonial citado, requiere fuente y aprobación aparte (PENDIENTE_CONFIRMAR).

Checklist de revisión por línea (antes de aceptarla):

1. Nombra solo `{recipeName}` del pedido vigente o no nombra plato; el hueco de variable es correcto.
2. Usa solo variables de la sección 5 y sobrevive a nombres vacíos.
3. Máximo 1-2 líneas, tono es-CL natural, sin humor forzado ni ofensas.
4. No promete memoria, tiempo, premios ni descuentos.
5. No afirma hechos reales, personas reales ni biografías de Friends.
6. No duplica exactamente otra línea del mismo evento y arquetipo.
7. Queda registrada en la tabla de trazabilidad con requirementID y estado `PROPUESTA`.
8. Si es de turista: solo observación sensorial del entorno, sin datos históricos.

## 9. Trazabilidad

| Set / bloque | requirementID | Condición | Estado |
|---|---|---|---|
| `Arrival` (sección 4.1) | HU-002, HU-009; VC-E06 | Cliente sentado antes de decidir | PROPUESTA |
| `Order` (4.2) | HU-002, HU-018; VC-E06 | Tras `RegisterDinerOrder` / `OnCustomerOrdered` | PROPUESTA |
| `WaitingSoft` (4.3) | HU-010, HU-009; VC-E06 | Cruces 0.60 y 0.30 | PROPUESTA |
| `WaitingUrgent` (4.4) | HU-010, HU-009; VC-E06 | Cruce 0.10 | PROPUESTA |
| `Served` (4.5) | HU-009, HU-018; VC-E06 | `OnCustomerServed(satisfied=true)` | PROPUESTA |
| `LeavingAngry` (4.6) | HU-009, HU-010; complementa HU-011; VC-E06 | Salida por paciencia agotada con causa confirmada | PROPUESTA |
| Combos plato/ocasión (4.7) | HU-018 | Tag de receta / franja / receta del día | PROPUESTA |
| Anti-repeat (sección 7) | HU-009 (filtros de repetición), HU-010 (una vez por umbral); aceptación `VDC-ORD-007-OC` | Todo evento | PROPUESTA |
| Variables (sección 5) | HU-002 (receta exacta) | Todo evento | PROPUESTA |
| Revisión ficción/patrimonio (sección 8) | HU-009 (turistas sin datos inventados) | Toda línea | PROPUESTA |

## 10. Cumplimiento de criterios de aceptación

Estado de cada criterio sobre este documento (contenido propuesto; revisión y aceptación pendientes):

- **Matriz authored es-CL por seis eventos y arquetipos:** cumplido; seis eventos derivados literalmente de la sección 4.1 de la fuente, con tres variantes por cada uno de los diez arquetipos del enum real.
- **Variables válidas:** cumplido; solo `{recipeName}`, `{recipeID}` y `{franja}` con fuente verificada y reglas de respaldo; etiqueta de mesa y nombre del jugador quedan PENDIENTE_CONFIRMAR y excluidos del MVP.
- **Tres variantes relevantes:** cumplido; tres líneas por evento y arquetipo, más tres combos de plato/ocasión.
- **Anti-repeat:** cumplido como regla de diseño; R1-R9 cubren repetición por cliente, rotación, cooldown, una sola activación 60/30/10 por pedido y resolución de competencia entre líneas.
- **Revisión de ficción/patrimonio:** cumplido; prohibiciones explícitas y checklist de ocho puntos por línea.

## 11. Coordinación, conflictos y pendientes

- **`VDC-ORD-007-OC`** implementa lo aquí propuesto (catálogo por evento/arquetipo, prioridad, anti-repeat, avisos); esta matriz no escribe C#.
- **`VDC-ORD-008-DEL` / `VDC-ORD-010-NV`:** la burbuja y la pizarra muestran tiempo y estado; el diálogo no incluye `mm:ss` ni etiquetas de mesa para no duplicar esa responsabilidad.
- **`VDC-EXP-006-DEL`** incluye "seis momentos de comanda" en su contenido; recomendación: reutilizar exactamente estos seis eventos y este anti-repeat, y aportar solo los momentos con historia (prioridad historia), sin crear una segunda lista de eventos.
- **Paquete 40 historias y recetas:** sus microguiones por historia (`vdc_story_###`) mandan como nivel historia; su regla de no inventar biografías de Friends coincide con la sección 8; su despedida «No alcancé a esperar, vuelvo otro día» se conserva como línea general canónica de `LeavingAngry`.
- **MX-02 "La comanda cuenta una historia"** (DISTRIBUCION, sección 2): esta matriz es la capa de diálogo; no crea quests ni una segunda máquina de estados.
- **ADR-ORDER-03/04:** no hay pedido manual ni acción de extender paciencia en el MVP; por eso ninguna línea ofrece disculpas que cambien el temporizador ni promete estirar la espera.
- **PENDIENTE_CONFIRMAR (bloqueantes suaves de integración):** etiqueta de mesa para diálogo, nombre del jugador, `orderId`/`customerSessionId` durables (contrato de `VDC-ORD-003-OC`), señal de causa de salida para `LeavingAngry`, assets para Familia/Celebridad/MisionEspecial, consumo runtime de `CustomerSO.*Dialogue`.
- No hay commit ni push autorizado; la revisión visual y la aprobación del propietario quedan pendientes.
