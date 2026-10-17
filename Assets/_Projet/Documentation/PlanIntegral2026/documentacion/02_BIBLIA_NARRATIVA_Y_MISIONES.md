# VILLA DEL CHEF — BIBLIA NARRATIVA PROPUESTA
**Aviso:** Todo personaje secundario, pasado personal, conflicto y capítulo desarrollado aquí es **PROPUESTA ORIGINAL**; no constituye canon ni hecho documentado de Vicuña hasta que el propietario lo acepte. No asignar rasgos a personas reales representadas en los sprites Friends. La voz inicial, nombre, selección de avatar y base modesta son ideas existentes confirmadas en los GDD. Se conserva un lenguaje chileno natural.

## 1. Logline y motor dramático
«Después de juntar peso por peso, una persona joven abre un local pequeño frente a una plaza de Vicuña. No pretende conquistar el mundo; quiere que el barrio aprenda a reconocer el aroma de su cocina. Pero un restaurante no se levanta solo: depende de los comerciantes vecinos, la memoria de las recetas, el trato a los demás y las decisiones que se toman cuando un servicio sale mal».
La **tensión central no es un villano**: elegir entre crecer rápido y mantener vínculos, calidad y ritmo de vida. La **promesa emocional**: el lugar cambia porque el jugador aprende a cuidar gente y platos. No castigar por jugar a decorar o cerrar temporalmente.

## 2. Universo en capas
- **Capa A — Vida cotidiana:** abrir el portón, cocinar, saludar a Bruno, escuchar reclamos, comprar cebollas, servir la once; 80% del tiempo de juego.
- **Capa B — Historias personales:** comerciantes y ayudantes tienen pequeñas preocupaciones, familias y aspiraciones ficticias; se descubren por órdenes, visitas y amistades. 15%, contenido optativo.
- **Capa C — Memoria del valle:** historias de productos, ferias, tradición culinaria elquina, astronomía y patrimonio, investigadas y distinguidas del contenido ficticio. 5%, en cartas, recetas y escenas contemplativas. Nunca asignar a Gabriela Mistral frases inventadas como citas auténticas.
La Plaza Gabriela Mistral es un referente visual externo en esta primera fase. No transformar la plaza en un restaurante jugable.

## 3. Personajes y funciones (roles del juego; historias de ficción sugeridas)
| Rol | Necesidad visible | Secreto/contradicción opcional de ficción | Expresión jugable | Relación que evoluciona |
|---|---|---|---|---|
| Protagonista elegido | Mantener abierto con recursos limitados | Duda si está preparado para dirigir personas | Aprende receta y contrata ayudante | Autonomía y responsabilidad |
| Voz inicial | Dar identidad y permiso para comenzar | Su presencia podría ser simple narración interior, no fantasma literal | Tutorial y hitos de reflexión | De guía a recuerdo, sin revelar «verdad» forzada |
| Elena, proveedora | Tener clientes de forma sostenible | Conserva una libreta de recetas familiares ficticia | Frutas, verduras, abastecimiento | Confianza, pedidos puntuales |
| Bruno, carnicero | Vender bien y no malgastar stock | Se esfuerza por sostener una tradición de oficio | Cortes, carne, frío, negociación | Respeto por calidad y desperdicio |
| Tomás, panadero/insumos según catálogo real | Coordinar hornadas | Tema personal no aprobado | Pan, masas y entregas | Cooperación con menú desayuno/once |
| Marina, especialista | Amplificar carta sin perder identidad | Tema por definir según `NPCSO` real | Especialidad existente del catálogo | Misiones regionales |
| Amelia, especialista | Animar ocasiones del barrio | Tema por definir | Eventos/recetas según datos | Participación comunitaria |
| Lucas, especialista | Habilitar mejoras/utensilios | Tema por definir | Mejoras/insumos según datos | Comercio justo |
| Sofía, especialista | Calidad del servicio | Tema por definir | Receta/servicio según catálogo | Reputación y críticas |
| Amigo/Helper | Apoyar sin ser automatismo perfecto | Personalidad seleccionable, no biografía real inventada | Llevar platos, limpiar, vestir uniforme | Trabajo en equipo |
| Crítico gastronómico (arquetipo) | Evaluar consistencia, no exigir velocidad imposible | Puede ser más justo de lo que parece | Pedido especial sin softlock | Retroalimentación constructiva |
| Turista del valle (arquetipo) | Probar algo local | Pregunta por ingredientes y su origen | Pide plato regional | Descubrimiento patrimonial |

**Regla de identidad:** Elena/Bruno/Tomás/etc. ya existen como NPCs técnicos; sus catálogos reales deben verificarse antes de escribir sus líneas como canon. Los Friends seleccionables pueden tener gustos, pero se asignan como etiquetas de ficción aprobadas, no biografías personales.

## 4. La campaña: 3 actos, 12 capítulos, final y modo libre
Cada capítulo tiene `storyID`, disparador, precondiciones, conflicto, loop jugable, diálogo corto, premio, bandera para guardado y alternativa si no se cumple. Evitar interrumpir una cocción o bloquear un cliente activo con cinematics. Todos los disparadores deben ser idempotentes.

### Acto I — El primer fuego
**CH01 — Un lugar propio.** El jugador confirma nombre, avatar y uniforme; llega al local, descubre 2 mesas iniciales, fogón, horno y mostrador, observa la cuadra en Vicuña actual. Meta: mirar las 3 estaciones, preparar 1 receta inicial, guardar. Diálogo: «Se ve chiquitito... pero es mío. Con que salga bien el primer plato, partimos». Recompensa: habilitar botón ABRIR. *Flag:* `story_ch01_complete`. Si faltan assets de outfit, bloquear selección y explicar, sin elegir otro avatar en silencio.

**CH02 — Primera mesa.** Aparece un cliente solo y luego una pareja. Meta: abrir, asignar mesa, recibir pedido, cocinar, servir, cobrar y limpiar. Conflicto: el protagonista quiere hacerlo todo a la vez. Diálogo cliente: «¿Aquí preparan algo calentito? Está buena la tarde, pero a esta hora igual corre aire». Recompensa: pequeña mejora de reputación y tutorial contextual de mesas. Si no hay mesa suficiente, mensaje de aforo; no abrir cliente sin salida.

**CH03 — Falta el ingrediente.** Pedido válido requiere un elemento ausente que puede comprarse cerca. Un vecino aconseja visitar a Bruno (si el catálogo confirma carne) o a la tienda de condimentos. Meta: salir por puerta, conversar, adquirir exactamente un ingrediente, volver y terminar preparación. Diálogo: «Venía por una cosa no más... y terminé aprendiendo el precio de todo». Recompensa: acceso al circuito de compra; mostrar CLP, stock y devolución segura por fallo. Alternativa: si tienda cerrada o desbloqueo de nivel, cambiar pedido tutorial a otro accesible sin regalar objeto.

**CH04 — Un par de manos.** Se desbloquea contratación de Friend distinto del protagonista con outfit completo. Meta: escoger ayudante, confirmar uniforme, servir dos mesas seguidas y retirar/reintegrar al pool si se desea. Conflicto: delegar sin perder control. Diálogo helper genérico: «Yo llevo los platos. Tú preocúpate de que salgan buenos, ¿ya?». Recompensa: menú PERSONAL.

### Acto II — La cocina tiene memoria
**CH05 — La receta que no sale igual.** Un pedido reiterado requiere mise en place: lavar, picar o procesar antes de la cocción. El cliente recuerda «como lo hacía en la casa» sin exigir una receta única auténtica. Meta: fabricar ingrediente intermedio y completar plato. Recompensa: catálogo de preparación avanzada. Alternativa: tutorial práctica sin consumir un ítem raro irrecuperable.

**CH06 — El día que se llenó.** Un almuerzo intenso activa preaviso de Frenesí. Meta: manejar al menos 2 grupos con un servicio exitoso y sin doble cobro, cerrar cuando decida el jugador. Conflicto: perseguir bonos o mantener satisfacción. Recompensa: sistema de frenesí; las penalizaciones deben ser reversibles. Diálogo: «Ya, esto se llenó de golpe. Que no cunda el pánico; primero los platos que están listos».

**CH07 — Un rincón a tu pinta.** Un vecino sugiere abrir espacio para dos muebles y decorar. Meta: mover una mesa con el local cerrado, rotar estación, cambiar suelo o pared y restablecer rutas. Conflicto: estética frente a circulación. Recompensa: decoración adicional. Si el movimiento bloquearía acceso a salida, mensaje con ruta de conflicto y cancelación intacta.

**CH08 — El sabor del valle.** Comercio regional desbloquea ingredientes elquinos y una receta aprobada del catálogo. Meta: conocer origen del ingrediente en una ficha corta y cocinar versión autorizada. Diálogo: «Acá cada familia tiene su manera. La cosa es hacerla con cariño y que se note». Recompensa: receta regional y fragmento de libreta. El contenido patrimonial de la ficha debe llevar fuente y no presentar ficción como historia real.

### Acto III — Una mesa para todos
**CH09 — Día de celebración.** El barrio realiza una jornada temática, por ejemplo 18 de septiembre en temporada, o una feria ficticia neutral fuera de temporada. Meta: ajustar menú recomendado a la franja, preparar lote y servir dos tipos de clientes. Recompensa: decoración temporal y diálogo variante. Evitar fechas reales obligatorias para progresar.

**CH10 — El plato de siempre.** Un cliente habitual solicita una receta conocida. Meta: alcanzar hito de maestría (se define contra umbral real de servicios pagados) y completar tres servicios consistentes. Conflicto: dominar no es solo producir rápido. Recompensa: estrella o insignia según la economía. Diálogo: «El plato es el mismo, pero ya se nota tu mano».

**CH11 — La elección del crecimiento.** Se ofrece una mejora de cocina o comedor dentro de la propiedad. El jugador decide priorizar capacidad, velocidad o estética; ambos caminos permiten completar el capítulo sin bloquear contenido. Meta: elegir y colocar una expansión de área válida, sostener un turno de servicio. Recompensa: registro visual de antes/después.

**CH12 — La mesa del barrio.** Una tarde especial reúne NPCs de apoyo. Meta: terminar un servicio completo, recibir feedback, cerrar cuando todos paguen, observar el local ampliado. No requiere «salvar la plaza» ni cerrar la ciudad. Diálogo final del protagonista: «Partimos con dos mesas y hartas dudas. Mira ahora... todavía queda caleta por aprender». Recompensa: epílogo, opción CONTINUAR EN MODO LIBRE, galería de hitos y nuevos objetivos de maestría. **Final del arco principal:** el barrio ya reconoce al restaurante; el jugador decide su propio ritmo.

### Epílogo y modo libre
Contenido de repetición: órdenes especiales, estaciones nuevas, retos de maestría, decoración, feriados, cumpleaños de NPC, turnos de once, cambios de ayudante, fichas culinarias reales desbloqueables, eventos anuales. Nunca eliminar la opción de jugar sin misión. Los capítulos pueden verse como «Libro de la Villa» con hechos desbloqueados y entradas marcadas por origen (historia ficticia, receta, dato patrimonial documentado).

## 5. Misiones secundarias de vecinos (sistema reusable)
Cada línea propone 3 etapas: `conocer necesidad -> resolver mediante loop de juego -> cambio visible`. Los premios son XP/reputación/ingredientes/recetas/decoración; evitar moneda nueva.
- **ELENA-A:** encargo sencillo de verduras -> **ELENA-B:** escoger producto de temporada -> **ELENA-C:** incluir ensalada o plato de huerta en menú.
- **BRUNO-A:** aprender diferencia de cortes -> **BRUNO-B:** conservar un insumo frío -> **BRUNO-C:** cocinar una preparación al punto y sin malgasto.
- **TOMAS-A:** comprar pan -> **TOMAS-B:** montar la once -> **TOMAS-C:** crear combinación salada con preparación anterior.
- **MARINA-A/B/C:** línea a redactar tras revisar catálogo y especialidad real del NPC, con un ingrediente, un proceso y un evento como arco.
- **AMELIA-A/B/C:** ayuda a menú temático, decoración o repostería según especialidad aprobada.
- **LUCAS-A/B/C:** materiales/utensilios de cocina, reparación y personalización, sujeto a catálogo.
- **SOFIA-A/B/C:** evaluación de satisfacción, repetición de cliente e invitación gastronómica, según rol exacto.
- **FRIEND-HELPER-A/B/C:** conocer asistente, guiar bandeja, resolver simultaneidad sin cambiar la identidad del Friend.
Cada línea debe tener variantes de error: stock agotado, falta de receta, restaurante cerrado, inventario insuficiente, evento vencido, cambios de rama o guardado reanudado.

## 6. Diálogo: guía de estilo, ejemplos listos para adaptación
**Registro:** modismos en dosis ligeras; no caricaturizar ni usar «po» en todas las frases. Duración ideal de microdiálogo 1–3 ventanas; opción omitir, voz sin sonido obligatorio, texto legible con accesibilidad.

**Introducción (mantener estructura aprobada):**
VOZ — «Hola... antes de partir necesito saber algo. ¿Cómo te llamas?»
JUGADOR — [entrada del nombre].
VOZ — «Listo entonces. De aquí pa' delante, esta historia es tuya».
PROTAGONISTA — «Chuta... es más chico de lo que me acordaba. Pero tiene lo necesario. Ya, a trabajar».

**Al comprar:**
VECINO — «¿Lo necesitas para ahora o vas a guardar un poco?»
JUGADOR — [Comprar / Revisar receta / Volver].
VECINO, sin stock — «Hoy se me acabó. Si quieres, vuelve cuando reponga».

**En cocina:**
HELPER — «Esa preparación todavía le falta. Mejor la dejamos terminar».
HELPER — «Mostrador lleno. Apenas se libere un espacio, sigo con esto».
JUGADOR — «La palta va primero al mesón, no a la parrilla».

**Servicio al cierre:**
CLIENTE — «¿Van a cerrar? Nos terminamos lo nuestro y dejamos libre, no se preocupe».
JUGADOR — «No entra nadie más, pero a esta mesa la atendemos hasta el final».

**Franja de once:**
CLIENTE — «Una oncecita para acompañar la tarde estaría de lujo».

**Frenesí (corto y opcional):**
HELPER — «¡Se viene gente! Ordenemos las bandejas y sale».
No forzar «horda de comensales» si se prioriza tono cozy; la secuencia cinemática del GDD debe pasar por aprobación UX, accesibilidad y control para omitir.

## 7. Estándar de datos para historias
Para cada línea conservar: `storyId` estable; `chapterIndex`; `prerequisites[]`; `triggerEvent`; `startScene`; `dialogueKeys[]`; `missionObjectives[]`; `rewardTransactions[]`; `saveFlags[]`; `fallbackLines[]`; `canSkip`; `isRepeatable`; `versionIntroduced`; `contentCategory (FICTION / DOCUMENTED / PROPOSED)`.
No asociar misión a coordenadas absolutas de escena ni a un sprite individual; usar NPC ID y puntos de anclaje. No otorgar recompensa si trigger se dispara 2 veces. Cada capítulo se puede reanudar tras cerrar app en cualquier subtarea y conserva progreso único.

## 8. Arcos y finales con complejidad sin forzar una novela
La complejidad proviene de **tres preguntas cruzadas**: ¿qué clase de restaurante creas?, ¿cómo tratas a la gente?, ¿qué tradiciones decides aprender? El epílogo puede combinar etiquetas de estilo obtenidas (restaurante familiar, cocina rápida, casa de sabores regionales) sin bloquear recetas. Variaciones en texto y decoración visual; no escribir tres juegos paralelos. Cada arco tiene una escena de presentación, al menos una acción real de cocina, un fallo posible recuperable y una consecuencia reconocible al visitar el barrio.

## 9. Primeros 30 minutos, minuto a minuto (objetivo de diseño, no timing verificado)
| Minutos | Interacción principal | Aprendizaje/feedback | Antifallo |
|---|---|---|---|
| 00–02 | Menú vivo, «toca para comenzar» | Control del inicio | Botón visible y contraste |
| 02–05 | Nombre, Friend, uniforme | Identidad irreversible en esa partida | Confirmación, atuendo incompleto bloqueado |
| 05–08 | Llegada a local y primera receta | Estación, inventario, CTA cocinar | Receta inicial accesible sin compra |
| 08–12 | Abrir, atender cliente solo | Mesa, pedido, plato listo | Sin aparición mientras está cerrado |
| 12–16 | Segundo grupo y mesa sucia | Capacidad y limpieza | Cliente único reserva mesa entera |
| 16–20 | Compra de ingrediente vecino | Dinero/stock e ida y vuelta | Ruta directa y vendedor accesible |
| 20–24 | Volver, preparar, entregar | Circuito completo de cocina | Instrucción específica de paso faltante |
| 24–27 | Elegir helper / mejorar espacio | Delegación y personalización | No preselección oculta |
| 27–30 | Cerrar con clientes presentes, guardar | Control de apertura, persistencia | Continuar restaura exactamente etapa |

## 10. Ejemplo de misión data-driven en formato de contrato
```
storyId: story_ch03_ingrediente_faltante
state: PROPUESTA
prerequisites: [story_ch02_complete, hasStarterKitchen]
trigger: firstEligibleMissingIngredientOrder
npcId: bruno_or_approved_vendor
objectives:
  - InspectMissingIngredient
  - PurchaseItemFromNeighbor
  - ReturnToKitchen
  - PrepareRequestedRecipe
  - ServeAndCollectPayment
completion: OnPaymentCommitted AND objectiveSetComplete
rewards: {xp: BALANCE_PENDING, reputation: BALANCE_PENDING}
flagsOnSuccess: [story_ch03_complete]
replay: false
fallback: [noStock: guideAlternativeOrWait, noFunds: offerAlternateAccessibleRecipe]
qa: [STORY-03-NORMAL, STORY-03-RESTOCK, STORY-03-RELOAD]
```

## 11. Revisión legal/editorial y referencias culturales
No publicar historias que impliquen hechos íntimos de Friends reales sin permiso. No presentar como documental un puesto, domicilio, calle o comercio ficticio. Los elementos patrimoniales (Torre Bauer, Gabriela Mistral, plaza) se basan en la investigación más nueva y referencias, que también exige corregir imágenes inventadas de la torre. Música licenciada y servicios externos son trabajo futuro. Conservar fuente/permiso de sprites y audios.
