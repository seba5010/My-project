# VILLA DEL CHEF — BIBLIA DE TRASFONDOS, HISTORIAS CRUZADAS Y CONSECUENCIAS

**Versión:** propuesta narrativa extendida, 16-10-2026. **Estatus:** NO CANON, pendiente de aprobación. Complementa `02_BIBLIA_NARRATIVA_Y_MISIONES.md` sin reemplazar los GDD originales. Los personajes de proveedores ya nombrados existen en los datos del proyecto, pero las historias descritas aquí son ficción creada para el juego. Verificar sus roles y productos reales en los ScriptableObjects antes de adaptar diálogos. Ninguna historia se atribuye a personas reales representadas en sprites Friends.

## A. Declaración dramática y límites jugables

**Tema:** la cocina se convierte en un lenguaje para pertenecer a un barrio. **Antítesis:** crecer a cualquier precio puede hacerte olvidar por qué abriste el local. **Síntesis jugable:** la excelencia y el cuidado no se excluyen; dependen de organizar trabajo, escuchar a otros y aceptar fallos sin convertir el juego en castigo. El jugador nunca perderá para siempre a un vecino, una receta principal o el restaurante por una elección narrativa. Las elecciones modifican diálogos, encargos, estética, relaciones y recompensas equivalentes, no abren paywalls ni bloquean el núcleo.

**Recursos dramáticos posibles (propuestas, independientes de monedas):** `communityTrust` por vecino (0–3), `storyChapter` (0–12), `memoryFragments` (colección no vendible), `neighborhoodChoice` (decisión estética), `milestonePhotos` (capturas/hitos de progresión). Estos datos serían nuevos: no inventar campos dentro del guardado existente sin un ADR y plan de migración. La reputación operativa continúa gobernando demanda, y nunca se identifica automáticamente con afecto personal.

**Tres capas:** superficie de tareas y servicio; arco humano opcional; trasfondo del Valle de Elqui con hechos patrimoniales identificados mediante fuentes específicas. Todas las escenas se dividen en (1) `before_order`, (2) `during_service` sin bloquear input, (3) `after_payment` o `on_close`, donde las conversaciones largas sí son admisibles. Si un diálogo se interrumpe, el juego conserva el progreso o lo repite sin recompensar de nuevo.

## B. Historia matriz — El cuaderno sin portada

**Premisa de ficción:** en la pequeña bodega del restaurante aparece un cuaderno de tapas gastadas. No contiene un tesoro oculto ni una conspiración del pueblo; tiene páginas de recetas, tachones de compras y nombres incompletos, sin atribución a Gabriela Mistral ni a un personaje histórico real. Varias personas del barrio creen reconocer preparaciones parecidas, pero ninguna reclama ser «dueña» de la versión única. El jugador reúne recuerdos por cocinar, compartir, comprar y mejorar el restaurante, no por recolectar objetos al azar.

**Misterio emocional:** ¿quién decidió que las recetas valiosas merecían anotarse? Al comienzo parece que solo importa la fórmula; al final la libreta registra también a las personas que se sentaron a comer. La «revelación» no es sobrenatural: el valor de la memoria surge de relaciones acumuladas. Se puede dejar inconcluso el cuaderno y jugar libremente, sin perder sistemas.

**Estructura de pistas:** cada proveedor proporciona una página o un recuerdo, siempre que se complete una acción relacionada con su oficio. Las páginas no cambian requisitos culinarios técnicos. El recetario muestra: nombre de ficción, capítulo fuente, recompensa ya recibida, indicador de hecho patrimonial con cita o ficción narrativa, botón de revisitar. Evitar fotos o datos personales de Friends reales.

## C. Arcos completos de los siete comerciantes (ficción optativa)

### NPC-ELENA — «Lo que alcanza para mañana»
- **Deseo externo:** que el huerto y las ventas sobrevivan a las fluctuaciones de compra.
- **Conflicto interno:** le cuesta pedir ayuda porque entiende el negocio como responsabilidad solitaria.
- **Acto 1 / `Q_ELENA_01` — La caja justa:** el jugador compra cantidades pequeñas, evita saturación de inventario y prepara una receta con verduras. Diálogo: «No se trata de llenar la bolsa, se trata de llevar lo que vas a ocupar». Condición: compra válida y servicio exitoso, no solo comprar. Recompensa: descuento ligero o paquete de semillas equivalente, una sola vez.
- **Acto 2 / `Q_ELENA_02` — Antes de que se eche a perder:** una entrega llega con vencimiento de ficción próximo. Enseña `freshness` y una receta alternativa; permite rehusar y cumplir con stock normal. Diálogo: «Da lata botar trabajo, pero peor es cocinar algo que ya no está bueno». Recompensa: desbloqueo informativo de conservación; no premiar comida dañada.
- **Acto 3 / `Q_ELENA_03` — La lista compartida:** el jugador planifica demanda para una once. El arco termina cuando Elena acepta coordinar una compra mayor sin perder autonomía. Resultado de afinidad alto: menú de temporada contextual. Bajo: mismo desbloqueo técnico y diálogo neutral. No castigo.
- **Relación cruzada:** Tomás recibe un ingrediente de Elena para un pan especial; completar ambas misiones muestra una conversación corta, sin necesidad de simultaneidad.

### NPC-BRUNO — «La medida de la confianza»
- **Deseo externo:** construir una clientela que respete calidad y seguridad alimentaria.
- **Contradicción:** es exigente con los cortes, pero teme que esa exigencia suene poco amable.
- **`Q_BRUNO_01` — Corte y cuenta:** consultar catálogo de carne, comprar solo con dinero suficiente, identificar receta compatible. Muestra desglose de precio, inventario y stock. El fallo por falta de fondos no descontará nada. Diálogo: «Primero mira lo que necesitas; después hablamos de cuánto llevas».
- **`Q_BRUNO_02` — La cadena de frío:** preparar, guardar o procesar carne sin romper una regla de higiene de juego; activar un tutorial que reconoce si el jugador ya posee el sistema. El objetivo no penaliza sin aviso. Diálogo: «Lo bonito del plato parte antes de prender la cocina».
- **`Q_BRUNO_03` — El pedido difícil:** durante un almuerzo de mucha demanda hay que elegir entre una receta más costosa y otra con insumos disponibles. Bruno reconoce una decisión responsable. Recompensa: acceso a una carne/corte del catálogo existente, no a un elemento inventado sin asset.
- **Relación cruzada:** Elena y Bruno pueden proponer un menú mixto; ningún conflicto termina en rivalidad destructiva.

### NPC-TOMÁS — «El horno no espera»
- **Deseo externo:** que el trabajo de madrugada sea visible y valorado.
- **Conflicto interno:** se acostumbra a prometer entregas antes de calcular tiempos.
- **`Q_TOMAS_01` — La primera hornada:** desbloquea y explica lotes, tiempos y panes solo si Tomás realmente vende pan/masa en sus datos. Diálogo: «La masa tiene sus tiempos, po. Apurarla a la mala no sirve».
- **`Q_TOMAS_02` — Una once con horario:** integrar `WorldClock` con recomendación de menú, sin prohibir cocinar el resto. Si el jugador llega en otro horario, el capítulo espera o permite práctica.
- **`Q_TOMAS_03` — Promesas anotadas:** el personaje aprende a estimar cantidades con el jugador; recompensa decoración de mesa o receta del catálogo. Demora eventual no bloquea producción básica.
- **Relación cruzada:** con Elena prepara un evento de pan y verduras; con Bruno una once reforzada. Las versiones son igual de valiosas.

### NPC-MARINA — «El plato de otra casa»
- **Deseo externo:** que su especialidad culinaria conserve identidad mientras dialoga con nuevas recetas.
- **Conflicto interno:** le incomoda que una receta familiar se proclame universal.
- **`Q_MARINA_01` — Dos maneras correctas:** comparación de ingredientes opcionales y receta del catálogo actual. El jugador aprende que «tradicional» no implica una única forma inmutable.
- **`Q_MARINA_02` — Preparar antes de prender:** tutorial de un preparado intermedio con `CraftingStation` y orden correcto de procesamiento. Salidas seguras por falta de estación.
- **`Q_MARINA_03` — La versión del barrio:** menú temporal que conserva nombre de ficción y ficha real revisada por separado. Diálogo: «Me gusta cómo la hiciste. No es igual a la mía, y está bien».
- **Relación cruzada:** aporta al cuaderno central una página sin nombres históricos inventados.

### NPC-AMELIA — «La fiesta que no sale perfecta»
- **Deseo externo:** generar encuentros donde todos se sientan invitados.
- **Conflicto interno:** intenta controlar demasiados detalles de cada evento.
- **`Q_AMELIA_01` — Listo el espacio:** decorar una mesa o sector sin bloquear rutas. Abre lección sobre capacidad y colisiones.
- **`Q_AMELIA_02` — Se acabó el ingrediente:** una fiesta sufre cambio de menú. Enseña sustitución de receta permitida y gestión de expectativas sin castigo extremo. Diálogo: «¿Y si cambiamos el plato? La idea es pasarlo bien, no andar corriendo con la lengua afuera».
- **`Q_AMELIA_03` — Que quede tiempo para conversar:** terminar un servicio y cerrar manualmente sin expulsar clientes. Al final Amelia aprende a dejar un espacio imperfecto. Recompensa: decoración de evento, no multiplicador permanente excesivo.
- **Relación cruzada:** conecta al cierre de capítulo 12.

### NPC-LUCAS — «Arreglar antes de agrandar»
- **Deseo externo:** que muebles y herramientas duren.
- **Conflicto interno:** admira lo nuevo, pero aprende a reparar primero.
- **`Q_LUCAS_01` — La mesa atravesada:** mover un mueble y comprobar que sigue existiendo paso a puerta, horno y mostrador; requerir test de `BuildManager`. Diálogo: «Mire, bonita queda, pero ¿por dónde pasa el que trae el plato?».
- **`Q_LUCAS_02` — Cada cosa a su escala:** ordenar cocina según orientación `front/back/side` sin rotar sprite arbitrariamente ni invalidar pies. Un vistazo de antes/después.
- **`Q_LUCAS_03` — Una mejora con sentido:** escoger entre comodidad y capacidad, con efectos equivalentes en progreso y sin elección irreversible. Enseña expansión dentro de la propiedad.
- **Relación cruzada:** Bruno solicita instalación de frío; requiere verificar si estación existe antes de usarla como objetivo.

### NPC-SOFIA — «La crítica que ayuda»
- **Deseo externo:** fomentar un servicio coherente y justo.
- **Conflicto interno:** su precisión puede sentirse fría para un restaurantero novato.
- **`Q_SOFIA_01` — El pedido no es un número:** acertar la mesa y persona destinataria, especialmente si dos pidieron la misma receta.
- **`Q_SOFIA_02` — Un error recuperable:** introducir un pedido errado controlado solo en modo tutorial, sin manipular una transacción real. Alternativamente, mostrar una historia de error anterior. Entrena disculpa, corrección y reserva atómica de platos.
- **`Q_SOFIA_03` — Lo que se ve al final:** recoger feedback después de cobrar, no premiar doblemente. Diálogo: «Atender bien no es que nunca falle algo. Es que sepai qué hacer cuando falla».
- **Relación cruzada:** puede felicitar la estrategia responsable de Bruno o el arreglo accesible de Lucas según banderas, sin requerir una rama exclusiva.

## D. Arco del protagonista — identidad elegida sin biografía impuesta

El personaje seleccionado conserva su rostro, nombre y vestuario real. La historia nunca presume edad, origen, familia, salud, sexo o condición de la persona que inspiró una hoja de sprites. En vez de biografía fija, el jugador puede elegir una **actitud narrativa** al responder (no altera rendimiento): `pragmatico`, `curioso`, `acogedor`. Los mismos acontecimientos tienen textos variantes y ninguna opción es «mala».

**Escena de decisión 1 — Primer plato fallido:** opción A «Anoto qué pasó» (curiosidad), B «Repito con calma» (perseverancia), C «Le pido un consejo» (comunidad). La reacción de otros NPC cambia y los estados funcionales permanecen. **Escena 2 — Primer cierre agotador:** el jugador decide si dedica el día siguiente a cocinar, ordenar o conversar. Son misiones equivalentes que pueden completarse en cualquier orden. **Escena 3 — Restaurante reconocido:** el nombre del jugador y sus primeros muebles aparecen en una galería de recuerdos, no en un guion que le adjudique un pasado.

## E. Arco del ayudante — amistad y trabajo

Todo Friend elegible puede ser ayudante, sin rol basado en supuestos personales. El juego genera rasgos mecánicos de ayudante por **arquetipo ficticio libre**, no por apariencia o identidad real: `metodico` (prefiere limpiar), `rapido` (prioriza entrega), `amable` (acompaña nuevos clientes). Antes de programar estos modificadores hay que aprobar equilibrio y persistencia; por ahora son solo variaciones de diálogo. El jugador puede cambiar de ayudante sin pérdidas ni resentimientos: el anterior vuelve al elenco disponible de comensales y nunca existe duplicado en escena.

**Microarco 1:** primera ayuda, aprendizaje de reserva de pedido. **Microarco 2:** el ayudante falla una ruta, se replanifica sin teleportarse; comentario breve después del servicio. **Microarco 3:** reconocimiento opcional y retrato en un tablero del personal, sin forzar relación romántica ni datos privados.

## F. Arquetipos recurrentes de clientes y estudiantes (opcionales)

Los estudiantes son **arquetipos ficticios de NPC**, no una simulación identificable de colegios, niños reales ni estudiantes concretos. Si se aprueba incorporarlos, llegan a horas plausibles sin reproducir recorridos escolares reales; pueden llegar solos o en grupos de 2–4, sujetos a capacidad, dinero y horario de juego. Compran colación/once según menú, tienen tolerancia moderada a espera, no consumen alcohol, pueden celebrar una buena atención y se retiran normalmente al cerrar. El edificio escolar no debe implementarse en la primera cuadra. En fechas festivas su aparición es una variante de demanda, nunca «misión escolar» obligatoria.

Otros arquetipos: vecina habitual, turista, trabajador del comercio, visitante aficionado a recetas regionales, familia, crítico, cliente impaciente. Los perfiles son datos de juego; todos usan los mismos estados transaccionales de pedido y pago para evitar complejidad paralela.

## G. Escenas pivotales completas — guiones de ejemplo

### `SCENE_CH03_MARKET_FIRST_VISIT`
**Disparo:** primer pedido viable con ingrediente faltante, comercio desbloqueado, tutorial aún no completado. **Lugar:** pasillo de la cuadra, frente al puesto. **Tiempo:** 20–35 segundos opcionales, durante juego pausado sólo si no hay clientes activos; si los hay se muestra ayuda breve no modal. 

- PROTAGONISTA: «Ya... esta receta pide algo que no tengo. ¿Dónde lo consigo sin irme tan lejos?»
- PANEL CONTEXTUAL: «Los proveedores están al lado del restaurante. Revisa precio, cantidad y stock antes de comprar».
- BRUNO (si corresponde a carne): «Buenas. ¿Qué andai buscando para el local?»
- PROTAGONISTA (opción A): «Quiero llevar justo lo que me falta». / (B): «Primero estoy cotizando».
- BRUNO: «Está bien. Peor es gastar por apuro y después no saber qué hacer con la compra».
- SISTEMA: el jugador selecciona producto y confirma; si fondos insuficientes, compra se rechaza con saldo y consejo, sin modificación de stock.
- PROTAGONISTA (éxito): «Listo. Ahora sí, vuelta a la cocina».

**Efecto:** bandera `market_intro_done` se marca solo tras compra confirmada; feedback y recompensa exactamente una vez. Si el proveedor no tiene stock o el pedido tutorial no es accesible, se activa variante `alternative_accessible_order`, sin regalo ni softlock.

### `SCENE_CH06_LUNCH_PRESSURE`
**Disparo:** hora de alta demanda o avance narrativo (modo tutorial controlado), 2 pedidos en espera, cocina disponible. **Duración:** 40–60 segundos de tensión jugable; no bloquear cámara ni interacción.

- AMELIA: «Se juntó harta gente, ¿cómo vai?»
- PROTAGONISTA: «Un poco a la rápida, pero vamos saliendo».
- AYUDANTE: «Yo reparto. Tú revisa lo que está listo antes de prender otra olla».
- SISTEMA: se destacan prioridades de estación y mostrador; la UI no selecciona automáticamente un plato incorrecto.
- CLIENTE: «No hay apuro extremo. Con que salga calentito, estamos».
- PROTAGONISTA (al cerrar): «Ya, aprendí. No sirve correr si dejo el mesón lleno».

**Efecto:** reconoce buen flujo de trabajo, no duplica monedas ni habilita multiplicadores permanentes por repetir cinematics. Falla aceptable: paciencia cae dentro de límites, el jugador aún puede recuperar servicio.

### `SCENE_CH12_COMMUNITY_TABLE`
**Disparo:** capítulo 12 disponible, último cliente pagó y el restaurante está en `Closed` sin pendientes. **Duración:** escena opcional de 60–90 segundos; puede omitirse y retomarse desde diario. Los personajes celebran como NPCs de ficción sin atribuir diálogos a Friends reales.

- ELENA: «Mira el movimiento que tiene ahora. Cuando partiste no cabía ni una caja».
- BRUNO: «Y te acuerdas de las primeras compras: venías con la lista a medio hacer».
- TOMÁS: «Lo bueno es que ya sabes cuánto demora una hornada».
- SOFÍA: «No fue todo perfecto. Pero supiste arreglar las cosas».
- PROTAGONISTA (A): «Sin ustedes habría sido distinto». / (B): «Todavía me queda mucho por aprender».
- VOZ INICIAL (si el jugador quiere oírla): «Así comienza otra parte de tu historia».
- SISTEMA: galería antes/después de restaurante; créditos del arco; botón `SEGUIR JUGANDO`.

**Efecto:** desbloquea epílogo y modo libre; no fuerza partida nueva, ni borra progresión, ni cierra tiendas. Solo se acredita una vez en el save.

## H. Estructura de quest/diálogo preparada para adaptación

```json
{
  "storyId": "Q_BRUNO_01",
  "status": "PROPOSED_NOT_CANON",
  "chapterRequired": 3,
  "npcId": "VERIFICAR_NPCSO",
  "triggers": ["vendor_catalog_open", "successful_purchase", "paid_order"],
  "prerequisites": ["market_intro_available", "station_recipe_compatible"],
  "stateFlags": ["started", "purchaseCounted", "orderPaid", "rewardClaimed"],
  "rewardTransactionId": "reward_Q_BRUNO_01_v1",
  "failureFallback": "alternate_recipe_from_available_stock",
  "evidenceForQa": ["save_before_after", "double_tap_no_duplication", "close_reopen_no_repeat"]
}
```

Los nombres de evento `vendor_catalog_open`, etc. son ejemplos de contrato narrativo, no eventos comprobados en `GameEvents.cs`. Antes de implementarlos, mapearlos a nombres reales o añadir adaptadores con pruebas.

## I. Calidad narrativa y localización

- Revisar cada escena con tres preguntas: ¿cambia algo observable?, ¿suena a conversación chilena natural?, ¿se puede omitir sin romper gameplay?
- Probar texto a velocidad lenta y opción de saltar. Ningún diálogo importante aparece sobre controles de estación activos.
- Cada misión entrega progreso de un sistema existente o una recompensa cosmética aprobada, nunca una moneda premium.
- Cualquier alusión a patrimonio real debe adjuntar referencia e indicar «ficción inspirada en Vicuña» cuando se mezclen elementos imaginados.
- Una narración «profunda» se logra con cambios y consecuencias comprensibles, no con giros fantásticos obligatorios. No inventar eventos ocurridos en edificios reales.

## J. Criterios de cierre de campaña

Un capítulo es `DONE` solo si (1) disparador no se repite indebidamente, (2) flags se guardan/restauran, (3) recompensa idempotente, (4) personajes y tiendas correctos, (5) diálogo se ve sin tapar HUD, (6) no hay softlocks por stock o nivel, (7) existe ruta de cancelación/reanudación, (8) se aprobó el canon, (9) hay captura/video PlayMode, (10) QA independiente lo repite en dispositivo. El arco 1–12 se cierra mediante una prueba de campaña en partida nueva y guardada a mitad.
