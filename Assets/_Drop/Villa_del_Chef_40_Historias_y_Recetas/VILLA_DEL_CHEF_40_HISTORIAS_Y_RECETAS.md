# VILLA DEL CHEF — 40 HISTORIAS Y 40 RECETAS REALES

> **Documento de diseño propuesto, 19/10/2026.** Repositorio: `seba5010/My-project`, `main` 91d471121462fa263889e31c4a6cc24ad090fa3b. Las historias son propuestas; el paquete incluye un lector Unity aditivo NO integrado ni probado en Play Mode.

> **Actualización importante del Git:** revisa `ACTUALIZACION_GIT_19_OCT_2026.md` y el módulo de carga en `IMPORTAR_EN_UNITY/`. La dirección actual distribuye las tareas por backlog y no autoriza commit/push sin revisión.

## Alcance y criterio editorial

- Cada historia utiliza un `RecipeSO` distinto que ya existe en Git; no se crearon nuevos platos, archivos Unity `.asset`, PNG ni `.meta`.
- El manifiesto apunta a 40 sprites existentes; imágenes reales no están copiadas en este paquete porque la lectura de binarios del conector GitHub no está disponible.
- Los ingredientes, cantidades, niveles, tiempos, estaciones y precios se transcribieron de los assets de recetas y sus referencias GUID comprobadas cuando fue posible. **Son valores internos del videojuego, no instrucciones culinarias domésticas.**
- Las historias, diálogos y recompensas narrativas son originales y **propuestas**, no canon ni funcionalidades implementadas.
- Los Friends pueden aparecer como personajes visuales elegibles, pero no se les atribuyen biografías o preferencias personales inventadas. Los clientes nuevos son ficción.
- La plaza es ambientación: no se afirma que haya comercios reales ni que la trama describe hechos históricos de Vicuña.
- No crear energía, gemas, tickets ni recompensas que se otorguen dos veces.

## Estructura de la campaña

- **Acto I — Primeras mesas:** historias 01–05. La nueva cocina abre con pocos recursos. Los clientes enseñan al jugador que un pedido también puede ser una conversación.
- **Acto II — Los oficios del barrio:** historias 06–10. Los vecinos muestran el valor del abastecimiento, la técnica, el horario y la confianza.
- **Acto III — Ollas que guardan recuerdos:** historias 11–15. Un cuaderno sin portada aparece en la despensa: sus páginas conectan comidas familiares y voces del barrio.
- **Acto IV — Lo que entrega la tierra:** historias 16–20. La huerta, el comercio y las decisiones contra el desperdicio se unen en recetas de temporada.
- **Acto V — Sabores de quienes llegan:** historias 21–25. Visitantes de otras zonas de Chile llevan historias al restaurante; no se confunde ficción con geografía patrimonial.
- **Acto VI — La once y las sobremesas:** historias 26–30. Los postres y las tardes de Vicuña invitan a escuchar, planificar y compartir sin apurar al jugador.
- **Acto VII — Feria de sabores:** historias 31–35. El local explora una carta variada y descubre que los platos populares y la identidad regional pueden convivir.
- **Acto VIII — La mesa del barrio:** historias 36–40. La campaña cierra con una jornada en la que cada visitante deja algo más que monedas: un recuerdo del restaurante.

## Tabla rápida de recetas

| Nº | Historia | Receta del repositorio | Nivel | Estación | Seg. | Precio juego |
|---:|---|---|---:|---|---:|---:|
| 01 | La primera ensalada | `rec_ensalada_chilena` | 1 | Cocina | 8 | 90 |
| 02 | Un completo para alcanzar la micro | `rec_completo_italiano` | 1 | Parrilla | 10 | 140 |
| 03 | La empanada prometida | `rec_empanada_queso` | 5 | Freidora | 10 | 150 |
| 04 | La pausa de media tarde | `rec_ave_palta` | 3 | Cocina | 9 | 150 |
| 05 | Una mesa para conversar | `rec_barros_jarpa` | 3 | Parrilla | 8 | 140 |
| 06 | El sándwich de Bruno | `rec_barros_luco` | 4 | Parrilla | 10 | 165 |
| 07 | La receta escrita a mano | `rec_empanada_pino` | 6 | Horno | 15 | 190 |
| 08 | El fuego compartido | `rec_asado_parrillero` | 8 | Parrilla | 17 | 270 |
| 09 | El sábado de los anticuchos | `rec_anticuchos` | 11 | Parrilla | 15 | 250 |
| 10 | Una elección italiana | `rec_as_italiano` | 2 | Parrilla | 11 | 160 |
| 11 | La olla de la vecina | `rec_charquican` | 7 | Cocina | 15 | 200 |
| 12 | Una cazuela para descansar | `rec_cazuela_pollo` | 7 | Cocina | 17 | 220 |
| 13 | Los ingredientes que alcanzan | `rec_carbonada` | 6 | Cocina | 15 | 210 |
| 14 | Pantrucas a fuego lento | `rec_pantrucas` | 9 | Cocina | 15 | 200 |
| 15 | El tomate del verano | `rec_tomatican` | 8 | Cocina | 14 | 195 |
| 16 | Las hojas de la huerta | `rec_humitas` | 10 | Cocina | 16 | 210 |
| 17 | La greda en la mesa | `rec_pastel_choclo` | 10 | Horno | 20 | 280 |
| 18 | La caja de porotos | `rec_porotos_granados` | 8 | Cocina | 19 | 250 |
| 19 | Una once en pleno invierno | `rec_porotos_con_riendas` | 9 | Cocina | 18 | 240 |
| 20 | Lo que rinde la olla | `rec_lentejas_con_longaniza` | 10 | Cocina | 17 | 230 |
| 21 | Desde la costa al valle | `rec_chupe_de_jaiba` | 15 | Horno | 20 | 310 |
| 22 | El caldillo esperado | `rec_caldillo_de_congrio` | 13 | Cocina | 19 | 270 |
| 23 | La empanada de camino | `rec_empanada_mariscos` | 12 | Freidora | 12 | 210 |
| 24 | Cambio de planes | `rec_empanada_camaron_queso` | 13 | Freidora | 11 | 220 |
| 25 | Una cazuela al regreso | `rec_cazuela` | 8 | Cocina | 18 | 240 |
| 26 | Un vaso frente a la plaza | `rec_mote_huesillos` | 5 | Cocina | 11 | 160 |
| 27 | Cuando llueve, se conversa | `rec_sopaipillas_pasadas` | 3 | Cocina | 12 | 130 |
| 28 | Roscas para celebrar | `rec_roscas` | 6 | Freidora | 10 | 155 |
| 29 | Una página manchada de leche | `rec_arroz_con_leche` | 4 | Cocina | 12 | 150 |
| 30 | El horno y la calma | `rec_leche_asada` | 5 | Horno | 15 | 180 |
| 31 | La visita de la feria | `rec_burger` | 1 | Parrilla | 12 | 130 |
| 32 | Algo sencillo, bien hecho | `rec_hotdog` | 1 | Parrilla | 10 | 110 |
| 33 | Para compartir en la mesa | `rec_fries` | 1 | Freidora | 8 | 80 |
| 34 | Noche de pizza en la Villa | `rec_pizza` | 1 | Horno | 20 | 190 |
| 35 | La reseña del crítico | `rec_steak` | 1 | Parrilla | 16 | 220 |
| 36 | Un sabor que llega de lejos | `rec_sushi` | 1 | Cocina | 15 | 210 |
| 37 | El caldo que reúne | `rec_ramen` | 1 | Cocina | 16 | 185 |
| 38 | Desayuno de otra parte | `rec_waffle` | 1 | Cocina | 10 | 125 |
| 39 | El pie y la primera foto | `rec_apple_pie` | 1 | Horno | 18 | 175 |
| 40 | La última página no está en blanco | `rec_lemon_pie` | 1 | Horno | 16 | 165 |

## Reglas generales de implementación

1. Para empezar, ofrecer solo episodios con `RecipeManager.IsRecipeOrderable(recipe)` verdadero, estación compatible y requisitos realmente alcanzables; respetar nivel y maestría.
2. Registrar cada historia con un ID inmutable `vdc_story_###` diferente a las 21 misiones de comerciantes ya existentes. Nunca reutilizar IDs `quest_<merchant>_01..03`.
3. El tablero de comandas, diálogos y temporizadores leen el mismo estado de `CustomerController`/`Table` y la misma comanda identificable. Prohibido crear una segunda fuente de paciencia.
4. No marcar historias como terminadas con el mero acto de cocinar: exigir servicio efectivo y cobro único o un evento narrativo expresamente definido.
5. Los capítulos son desbloqueos narrativos, no sustituyen los niveles reales del menú. El jugador conserva modo libre.
6. Los recompensas de monedas/XP vienen de la receta existente; la historia otorga fragmentos textuales, recuerdos y diálogos, no dinero adicional sin aprobación de balance.
7. La historia se puede saltar o pausar sin detener la producción ni castigar a clientes que esperan.
8. Todo episodio admite reinicio ante abandono y guarda banderas de cobro/recompensa únicas por `story_id` y `order_id`.
9. Artística: enlazar PNG/SO existentes y reutilizar sprites nativos; jamás regenerar o sobreescribir assets originales como atajo.
10. Los diálogos tienen variación corta por actitud, pero las opciones no bloquean pedidos ni progreso; localización es-CL natural.

## Historias completas


### ACTO I — Primeras mesas
La nueva cocina abre con pocos recursos. Los clientes enseñan al jugador que un pedido también puede ser una conversación.

#### 01. La primera ensalada (`vdc_story_001`)

**Personajes:** Elena y una vecina ficticia. **Momento:** Primer mediodía. **Estado:** PROPUESTA. **Prioridad:** P0.

**Historia — presentación.** Elena deja una pequeña caja de verduras a la puerta. Una vecina quiere comer algo fresco, pero el chef aún no sabe organizar la despensa.

**Problema jugable.** La clienta empieza a esperar mientras el jugador descubre que la receta exige productos preparados, no solo comprados.

**Microguion con tres momentos.**

- **Al pedir:** Vecina: «¿Tienen algo fresquito? Con este calor, me vendría bien».
- **Durante el servicio:** Elena: «Mira primero cómo están los tomates; lo bueno parte por tratarlos bien».
- **Al recibir el plato:** Vecina: «Se nota el cuidado. Voy a recomendar este lugar».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Ofrecer atención tranquila. B) Explicar que el local está empezando.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_ensalada_chilena` — Ensalada Chilena Fresca.
- **Desbloqueo:** nivel 1 | **Estación:** Cocina | **Cocción base:** 8 segundos | **Venta:** 90 monedas del juego.
- **Descripción de asset:** Ensalada fresca de tomates en gajos con cebolla en pluma lavada.
- **Ingredientes exactos declarados por RecipeSO:** ing_tomate_picado ×2, ing_cebolla_picada ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_ensalada_chilena.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_ensalada_chilena_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Lavar o procesar lo requerido, cocinar o preparar la ensalada en la estación configurada y entregarla antes de que se agote la paciencia.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Tutorial de cadena de ingrediente y primera comanda.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Elena recuerda que el primer plato de la casa fue una ensalada sencilla.

**QA obligatorio `STORY-001`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 02. Un completo para alcanzar la micro (`vdc_story_002`)

**Personajes:** Trabajador ficticio del barrio. **Momento:** Almuerzo breve. **Estado:** PROPUESTA. **Prioridad:** P0.

**Historia — presentación.** Un trabajador entra con el tiempo justo y pide un completo italiano. El protagonista reconoce la importancia de saber cuánto tarda cada parte.

**Problema jugable.** La vienesa ya está cocida, pero la palta y el tomate necesitan su preparación: una comanda urgente pone a prueba la organización.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «Un italiano, porfa. Me queda poquito tiempo».
- **Durante el servicio:** Ayudante: «Yo reviso el mesón; tú ve lo que falta, ¿ya?».
- **Al recibir el plato:** Cliente: «¡Salió justo a tiempo! Qué buena mano».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Priorizar la comanda urgente. B) No saltarse la preparación segura.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_completo_italiano` — Completo Italiano.
- **Desbloqueo:** nivel 1 | **Estación:** Parrilla | **Cocción base:** 10 segundos | **Venta:** 140 monedas del juego.
- **Descripción de asset:** Clásico completo chileno con vienesa, palta molida, tomate fresco y mayonesa casera.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_vienesa_cocida ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_mayonesa ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_completo_italiano.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_completo_italiano_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Identificar la receta solicitada en la comanda, producir componentes faltantes con los equipos reales y entregar al cliente correcto.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Paciencia regresiva y prioridad visual sin bonificar la velocidad injustamente.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El local aprende a mostrar tiempos de espera comprensibles.

**QA obligatorio `STORY-002`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 03. La empanada prometida (`vdc_story_003`)

**Personajes:** Tomás y una clienta ficticia. **Momento:** Primeras tardes. **Estado:** PROPUESTA. **Prioridad:** P0.

**Historia — presentación.** Tomás promete recomendar el restaurante a una vecina, que aparece esperando una empanada de queso.

**Problema jugable.** El chef descubre que la masa preparada y la freidora son condiciones reales; la recomendación no puede cumplirse improvisando ingredientes.

**Microguion con tres momentos.**

- **Al pedir:** Tomás: «Le dije que acá sale algo rico para la tarde».
- **Durante el servicio:** Vecina: «¿Una empanada de queso? Me recuerda las salidas de la pega».
- **Al recibir el plato:** Tomás: «Cumpliste. A veces una promesa empieza con una buena masa».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Avisar que tomará un momento. B) Pedir consejo a Tomás.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_empanada_queso` — Empanada de Queso Frita.
- **Desbloqueo:** nivel 5 | **Estación:** Freidora | **Cocción base:** 10 segundos | **Venta:** 150 monedas del juego.
- **Descripción de asset:** Masa frita crujiente con relleno de queso fundido.
- **Ingredientes exactos declarados por RecipeSO:** ing_masa_amasada ×1, ing_cheese ×2.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_empanada_queso.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_empanada_queso_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Confirmar que nivel, freidora y masa estén disponibles, preparar y servir una empanada válida.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Encargo vecinal con requisitos de estación y desbloqueo.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Tomás decide visitar el local cuando hay una nueva hornada.

**QA obligatorio `STORY-003`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 04. La pausa de media tarde (`vdc_story_004`)

**Personajes:** Estudiante ficticia adulta. **Momento:** Once. **Estado:** PROPUESTA. **Prioridad:** P0.

**Historia — presentación.** Una estudiante universitaria quiere una comida rápida antes de volver a estudiar. La oportunidad permite presentar un cliente habitual sin biografía real.

**Problema jugable.** La clienta duda entre quedarse y llevarse un recuerdo del buen trato; el jugador debe respetar el pedido elegido por el sistema.

**Microguion con tres momentos.**

- **Al pedir:** Clienta: «¿Me haces un ave palta? Ando estudiando todo el día».
- **Durante el servicio:** Chef: «Claro, lo preparo como corresponde».
- **Al recibir el plato:** Clienta: «La próxima vez vengo con más calma».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Conversar brevemente. B) Despedir con cordialidad.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_ave_palta` — Ave Palta.
- **Desbloqueo:** nivel 3 | **Estación:** Cocina | **Cocción base:** 9 segundos | **Venta:** 150 monedas del juego.
- **Descripción de asset:** Pechuga de pollo desmenuzada mezclada con palta Hass y mayonesa casera.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_pollo_desmenuzado ×1, ing_palta_molida ×1, ing_mayonesa ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_ave_palta.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_ave_palta_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar pan, pollo, palta y mayonesa definidos en el RecipeSO, y registrar la primera visita satisfecha.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Primer perfil de cliente recurrente; alternativa sin memoria si P1 no existe.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Una visita futura puede reconocer el buen servicio, si se implementa memoria persistente.

**QA obligatorio `STORY-004`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 05. Una mesa para conversar (`vdc_story_005`)

**Personajes:** Pareja ficticia. **Momento:** Atardecer. **Estado:** PROPUESTA. **Prioridad:** P0.

**Historia — presentación.** Dos personas ocupan una mesa pequeña y desean compartir el momento mientras una pide un Barros Jarpa.

**Problema jugable.** El chef debe evitar confundir reservas de platos y respetar que la mesa de dos queda ocupada, aunque uno de los pedidos llegue primero.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «Venimos a conversar un rato. Un Barros Jarpa me tinca perfecto».
- **Durante el servicio:** Ayudante: «Esta mesa tiene dos pedidos distintos; no los mezclemos».
- **Al recibir el plato:** Cliente: «Da gusto cuando se acuerdan de cada uno».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Priorizar el plato listo. B) Mantener orden original de servicio.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_barros_jarpa` — Barros Jarpa.
- **Desbloqueo:** nivel 3 | **Estación:** Parrilla | **Cocción base:** 8 segundos | **Venta:** 140 monedas del juego.
- **Descripción de asset:** Sándwich caliente con cerdo tierno y queso fundido.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_cerdo_cocido ×1, ing_cheese ×2.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_barros_jarpa.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_barros_jarpa_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Registrar las dos órdenes como individuos, preparar el sándwich y entregar a quien lo pidió.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Servicio grupal y asignación por identidad.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El diario recuerda que un buen comedor cuida a cada persona, no solo el número de mesa.

**QA obligatorio `STORY-005`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO II — Los oficios del barrio
Los vecinos muestran el valor del abastecimiento, la técnica, el horario y la confianza.

#### 06. El sándwich de Bruno (`vdc_story_006`)

**Personajes:** Bruno. **Momento:** Hora de apertura. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Bruno comenta que un cliente aprecia un Barros Luco preparado con carne bien trabajada.

**Problema jugable.** El local necesita una estación de parrilla funcional y los insumos correctos, sin simular producción mediante diálogos.

**Microguion con tres momentos.**

- **Al pedir:** Bruno: «La carne buena merece su tiempo, aunque sea un sánguche».
- **Durante el servicio:** Cliente: «Vengo por ese Barros Luco que me recomendaron».
- **Al recibir el plato:** Bruno: «Ya vas entendiendo: vender bien también es cocinar bien».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Pedir información del corte. B) Consultar precio antes de comprar.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_barros_luco` — Barros Luco.
- **Desbloqueo:** nivel 4 | **Estación:** Parrilla | **Cocción base:** 10 segundos | **Venta:** 165 monedas del juego.
- **Descripción de asset:** Sándwich de carne de vacuno caliente y queso derretido.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_vacuno_asado ×1, ing_cheese ×2.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_barros_luco.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_barros_luco_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Comprar o localizar insumos reales, asar si es necesario y servir una orden con resultado único.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Proveedor conectado a cadena de producción.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** La confianza con Bruno mejora mediante el servicio, sin duplicar su arco de misiones existente.

**QA obligatorio `STORY-006`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 07. La receta escrita a mano (`vdc_story_007`)

**Personajes:** Tomás. **Momento:** Día tranquilo. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Entre papeles viejos aparece una nota sobre una empanada de pino. Tomás reconoce la preparación, pero no afirma ser dueño de su versión.

**Problema jugable.** Falta completar la cadena de masa, pino y huevo cocido antes de hornear.

**Microguion con tres momentos.**

- **Al pedir:** Tomás: «La receta está anotada a medias; igual algo nos dice».
- **Durante el servicio:** Chef: «La terminamos preparando, no adivinando».
- **Al recibir el plato:** Tomás: «Guarda la página. Tal vez alguien la recuerde después».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Anotar qué ingrediente faltó. B) Preguntar por otra interpretación.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_empanada_pino` — Empanada de Pino al Horno.
- **Desbloqueo:** nivel 6 | **Estación:** Horno | **Cocción base:** 15 segundos | **Venta:** 190 monedas del juego.
- **Descripción de asset:** Empanada horneada, rellena de pino de carne y huevo duro.
- **Ingredientes exactos declarados por RecipeSO:** ing_masa_amasada ×1, ing_pino_carne ×1, ing_huevo_cocido ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_empanada_pino.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_empanada_pino_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Obtener preparados requeridos, hornear y servir la empanada de pino, desbloqueando solo una página narrativa ficticia.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Memoria coleccionable no vendible y receta real sin modificación.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Se incorpora el primer fragmento del cuaderno sin portada.

**QA obligatorio `STORY-007`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 08. El fuego compartido (`vdc_story_008`)

**Personajes:** Bruno y familia ficticia. **Momento:** Fin de semana. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una familia pide un asado y el chef aprende que muchas tareas son previas a encender la parrilla.

**Problema jugable.** Una de las referencias de ingredientes de la receta requiere auditoría del GUID; el episodio no debe activarse si Unity detecta datos inválidos.

**Microguion con tres momentos.**

- **Al pedir:** Bruno: «No se trata de poner todo al fuego al mismo tiempo».
- **Durante el servicio:** Ayudante: «Revisemos la lista completa antes de prometer el pedido».
- **Al recibir el plato:** Familia: «Comimos juntos, que era lo importante».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Organizar ingredientes por pasos. B) Pedir revisión del catálogo.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_asado_parrillero` — Asado Criollo a la Parrilla.
- **Desbloqueo:** nivel 8 | **Estación:** Parrilla | **Cocción base:** 17 segundos | **Venta:** 270 monedas del juego.
- **Descripción de asset:** Cortes selectos asados a la parrilla con papas asadas.
- **Ingredientes exactos declarados por RecipeSO:** ing_vacuno_asado ×1, ing_cerdo_asado ×1, ing_bacon ×1, ing_papa_asada ×1, GUID_b730c0d45e6f7a8b0c9d8e7f6a5b4c32 ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_asado_parrillero.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_asado_parrillero_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Validar integridad de receta, preparar carne y papas, asar y servir a la mesa grupal.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** QA de referencia GUID, producción y evento grupal.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Bruno reconoce la mejora de la cocina, siempre que la receta sea viable.

**QA obligatorio `STORY-008`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 09. El sábado de los anticuchos (`vdc_story_009`)

**Personajes:** Amelia y grupo ficticio. **Momento:** Sábado de feria. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Amelia propone un encuentro barrial con anticuchos. El encargo introduce cocina para grupos sin requerir una feria gigante.

**Problema jugable.** Los comensales llegan juntos y la lista de pedidos debe conservar las asignaciones individuales.

**Microguion con tres momentos.**

- **Al pedir:** Amelia: «No hay que llenar la plaza de cosas; con compartir ya basta».
- **Durante el servicio:** Ayudante: «Tenemos varias porciones, pero cada mesa lleva su cuenta».
- **Al recibir el plato:** Amelia: «Qué bonito salió sin apurar a nadie».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Hacer una tanda pequeña. B) Revisar stock y capacidad.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_anticuchos` — Anticuchos Parrilleros Criollos.
- **Desbloqueo:** nivel 11 | **Estación:** Parrilla | **Cocción base:** 15 segundos | **Venta:** 250 monedas del juego.
- **Descripción de asset:** Brochetas con vacuno, cerdo, longaniza y cebolla asada.
- **Ingredientes exactos declarados por RecipeSO:** ing_vacuno_asado ×1, ing_cerdo_asado ×1, ing_longaniza ×1, ing_cebolla_asada ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_anticuchos.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_anticuchos_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar anticuchos con la parrilla y atender un grupo con cobros idempotentes.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Evento acotado, pedidos grupales y prevención de doble cobro.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El restaurante se vuelve una opción para encuentros vecinales.

**QA obligatorio `STORY-009`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 10. Una elección italiana (`vdc_story_010`)

**Personajes:** Sofía y un viajero ficticio. **Momento:** Hora de almuerzo. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Un viajero no sabe qué pedir y Sofía sugiere el As Italiano. La escena enseña a describir platos sin engañar al cliente.

**Problema jugable.** El plato incluye carne preparada, pan, palta y tomate; podría no ser viable si faltan equipos o componentes.

**Microguion con tres momentos.**

- **Al pedir:** Viajero: «¿Qué me recomiendas que salga bueno de verdad?».
- **Durante el servicio:** Sofía: «Recomienda lo que puedes preparar, no lo que suena más elegante».
- **Al recibir el plato:** Viajero: «Me gustó que me explicaran antes de pedir».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Destacar plato viable. B) Ofrecer otra receta válida.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_as_italiano` — As Italiano.
- **Desbloqueo:** nivel 2 | **Estación:** Parrilla | **Cocción base:** 11 segundos | **Venta:** 160 monedas del juego.
- **Descripción de asset:** Carne de vacuno salteada en pan de completo con palta y tomate.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_vacuno_frito ×1, ing_palta_molida ×1, ing_tomate_picado ×1, ing_mayonesa ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_as_italiano.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_as_italiano_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Revisar elegibilidad del menú, confirmar el pedido y atenderlo en el tiempo indicado.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Recomendación del chef y menú consciente del stock/estaciones.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Sofía anota el principio de la honestidad en el servicio.

**QA obligatorio `STORY-010`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO III — Ollas que guardan recuerdos
Un cuaderno sin portada aparece en la despensa: sus páginas conectan comidas familiares y voces del barrio.

#### 11. La olla de la vecina (`vdc_story_011`)

**Personajes:** Vecina habitual ficticia. **Momento:** Tarde fría. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una vecina recuerda el charquicán que cocinaban en su casa. El chef no intenta reproducir un recuerdo ajeno palabra por palabra: prepara su propia versión.

**Problema jugable.** Un ingrediente procesado faltante obliga a completar la ruta culinaria en vez de producir comida instantánea.

**Microguion con tres momentos.**

- **Al pedir:** Vecina: «El charquicán nunca me queda igual dos veces».
- **Durante el servicio:** Chef: «Quizá cada cocina tiene su propio sabor».
- **Al recibir el plato:** Vecina: «No es el de mi casa, pero me gustó el tuyo».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Preguntar por su recuerdo. B) Escuchar sin interrumpir el turno.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_charquican` — Charquicán Campesino.
- **Desbloqueo:** nivel 7 | **Estación:** Cocina | **Cocción base:** 15 segundos | **Venta:** 200 monedas del juego.
- **Descripción de asset:** Papas y zapallo con carne desmenuzada y sofrito.
- **Ingredientes exactos declarados por RecipeSO:** ing_vacuno_cocido ×1, ing_papa_cocida ×1, ing_zapallo ×1, ing_cebolla_frita ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_charquican.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_charquican_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Completar insumos cocidos y sofrito, cocinar charquicán y registrar una nueva memoria de cliente.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Variante narrativa según actitud Curioso/Acogedor/Pragmático.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cuaderno anota que hay muchas maneras de recordar una receta.

**QA obligatorio `STORY-011`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 12. Una cazuela para descansar (`vdc_story_012`)

**Personajes:** Turista ficticia. **Momento:** Almuerzo de invierno. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una turista cansada busca una comida familiar después de recorrer la zona.

**Problema jugable.** Los ingredientes de cazuela usan productos ya cocidos y verduras; el reto es reunirlos antes de que la paciencia caiga.

**Microguion con tres momentos.**

- **Al pedir:** Turista: «¿Habrá una cazuelita? Quiero sentarme un rato».
- **Durante el servicio:** Ayudante: «Las ollas están ocupadas; revisemos qué está preparado».
- **Al recibir el plato:** Turista: «Me vino bien ese descanso. Gracias».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Dar estimación de espera. B) Recomendar opción disponible.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_cazuela_pollo` — Cazuela de Pollo de Campo.
- **Desbloqueo:** nivel 7 | **Estación:** Cocina | **Cocción base:** 17 segundos | **Venta:** 220 monedas del juego.
- **Descripción de asset:** Cazuela de pollo con verduras de la huerta y caldo.
- **Ingredientes exactos declarados por RecipeSO:** ing_pollo_cocido ×1, ing_papa_cocida ×1, ing_choclo_cocido ×1, ing_zapallo ×1, ing_arroz ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_cazuela_pollo.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_cazuela_pollo_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Confirmar cocina y componentes, elaborar cazuela de pollo y atender con calma.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Aviso de demora sin alterar arbitrariamente el temporizador.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** La turista puede volver con otro diálogo de agradecimiento.

**QA obligatorio `STORY-012`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 13. Los ingredientes que alcanzan (`vdc_story_013`)

**Personajes:** Elena. **Momento:** Jornada de compras. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Elena recomienda cocinar una carbonada para aprovechar productos disponibles.

**Problema jugable.** Comprar de más produciría desperdicio; comprar de menos impediría completar los platos.

**Microguion con tres momentos.**

- **Al pedir:** Elena: «Fíjate en cuánto necesitas, no en llenar la bolsa».
- **Durante el servicio:** Chef: «Mejor revisar la comanda antes de comprar».
- **Al recibir el plato:** Elena: «Así da gusto trabajar contigo».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Compra justa. B) Usar productos existentes.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_carbonada` — Carbonada Casera.
- **Desbloqueo:** nivel 6 | **Estación:** Cocina | **Cocción base:** 15 segundos | **Venta:** 210 monedas del juego.
- **Descripción de asset:** Guiso de carne picada, verduras y arroz.
- **Ingredientes exactos declarados por RecipeSO:** ing_vacuno_picado ×1, ing_papa_cocida ×1, ing_zapallo ×1, ing_arroz ×1, ing_zanahoria ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_carbonada.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_carbonada_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Revisar receta, calcular cantidades faltantes desde inventario y preparar carbonada.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Lista de faltantes calculada con SO; sin nuevas monedas.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Un registro narrativo destaca que el chef aprendió a planificar.

**QA obligatorio `STORY-013`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 14. Pantrucas a fuego lento (`vdc_story_014`)

**Personajes:** Cliente mayor ficticio. **Momento:** Día nublado. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Un cliente mayor busca pantrucas, pero no cuenta una historia personal reconocible ni de una persona real.

**Problema jugable.** El caldo, la harina y el huevo requieren coordinación; no todas las preparaciones pueden terminar simultáneamente.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «¿Preparan pantrucas? Hace rato que no como».
- **Durante el servicio:** Ayudante: «Hay que hacer las cosas en orden, pero vamos bien».
- **Al recibir el plato:** Cliente: «Gracias por tomarse el tiempo».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Preparar stock anticipado. B) Mantener una estación libre.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_pantrucas` — Pantrucas Criollas.
- **Desbloqueo:** nivel 9 | **Estación:** Cocina | **Cocción base:** 15 segundos | **Venta:** 200 monedas del juego.
- **Descripción de asset:** Caldo con tiritas de masa fina y huevo cocido.
- **Ingredientes exactos declarados por RecipeSO:** ing_caldo ×1, ing_flour ×1, ing_huevo_cocido ×1, ing_cebolla_picada ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_pantrucas.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_pantrucas_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Secuenciar producción, cocinar en cocina y entregar antes del abandono.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Mise en place y gestión de estaciones.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cuaderno recibe una nota sobre la paciencia compartida.

**QA obligatorio `STORY-014`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 15. El tomate del verano (`vdc_story_015`)

**Personajes:** Elena. **Momento:** Almuerzo estival. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Elena trae tomates maduros y propone un tomaticán, receta que conecta la huerta con el restaurante.

**Problema jugable.** Un cambio de temporada narrativo podría ofrecer una misión alternativa si el cultivo no existe en la partida.

**Microguion con tres momentos.**

- **Al pedir:** Elena: «Los tomates están en su punto; no dejemos que se pierdan».
- **Durante el servicio:** Chef: «Los usamos en algo que la gente quiera pedir».
- **Al recibir el plato:** Elena: «Eso sí que es aprovechar la temporada».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Priorizar el huerto. B) Comprar solo faltantes.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_tomatican` — Tomaticán de Campo.
- **Desbloqueo:** nivel 8 | **Estación:** Cocina | **Cocción base:** 14 segundos | **Venta:** 195 monedas del juego.
- **Descripción de asset:** Tomates, choclo y carne de vacuno salteada.
- **Ingredientes exactos declarados por RecipeSO:** ing_tomate_picado ×2, ing_choclo_cocido ×1, ing_vacuno_picado ×1, ing_cebolla_picada ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_tomatican.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_tomatican_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Comprar/cosechar ingredientes viables, preparar tomaticán y servir una comanda real.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Disponibilidad estacional opcional sin bloqueo del menú general.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Elena comparte una pista sobre otra página del cuaderno.

**QA obligatorio `STORY-015`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO IV — Lo que entrega la tierra
La huerta, el comercio y las decisiones contra el desperdicio se unen en recetas de temporada.

#### 16. Las hojas de la huerta (`vdc_story_016`)

**Personajes:** Elena y vecina ficticia. **Momento:** Día de cosecha. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una vecina pide humitas y el chef aprende que la preparación del choclo importa tanto como la cocción.

**Problema jugable.** La receta exige choclo ya convertido en pastelera; entregar choclo crudo no cumple.

**Microguion con tres momentos.**

- **Al pedir:** Vecina: «Si salen humitas, avísame. Vine con ganas».
- **Durante el servicio:** Elena: «Primero se prepara el choclo, después vemos la olla».
- **Al recibir el plato:** Vecina: «Así sí. Quedaron con cariño».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Usar parte de cosecha. B) Comprar preparado equivalente si existe.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_humitas` — Humitas Chilenas con Albahaca.
- **Desbloqueo:** nivel 10 | **Estación:** Cocina | **Cocción base:** 16 segundos | **Venta:** 210 monedas del juego.
- **Descripción de asset:** Pasta de choclo con albahaca y cebolla.
- **Ingredientes exactos declarados por RecipeSO:** ing_choclo_pastelera ×2, ing_cebolla_frita ×1, ing_albahaca ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_humitas.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_humitas_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Obtener pastelera y albahaca, completar cocción y servir.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Grafo de ingredientes y estación de cocina.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El huerto aparece como una fuente útil, no decorativa.

**QA obligatorio `STORY-016`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 17. La greda en la mesa (`vdc_story_017`)

**Personajes:** Amelia. **Momento:** Almuerzo de familia. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Amelia ayuda a organizar una mesa familiar alrededor de un pastel de choclo.

**Problema jugable.** El horno está ocupado y el grupo necesita sentarse sin obstruir el acceso de los ayudantes.

**Microguion con tres momentos.**

- **Al pedir:** Amelia: «No necesitamos una mesa enorme, solo estar juntos».
- **Durante el servicio:** Ayudante: «El horno termina pronto; dejemos libre el pasillo».
- **Al recibir el plato:** Amelia: «Que se repita, cuando quieran».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Reacomodar comedor antes de abrir. B) Esperar estación desocupada.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_pastel_choclo` — Pastel de Choclo en Greda.
- **Desbloqueo:** nivel 10 | **Estación:** Horno | **Cocción base:** 20 segundos | **Venta:** 280 monedas del juego.
- **Descripción de asset:** Pastel de choclo con pino y huevo.
- **Ingredientes exactos declarados por RecipeSO:** ing_choclo_pastelera ×2, ing_pino_carne ×1, ing_huevo_cocido ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_pastel_choclo.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_pastel_choclo_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Montar mesa transitable, preparar pastel y llevar cada porción al comensal correcto.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Decoración con validación de rutas y servicio simultáneo.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Amelia recuerda el primer almuerzo familiar exitoso del local.

**QA obligatorio `STORY-017`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 18. La caja de porotos (`vdc_story_018`)

**Personajes:** Elena. **Momento:** Temporada de huerta. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Elena propone un plato de porotos granados para mostrar cómo la tierra alimenta la mesa.

**Problema jugable.** El chef tiene pocas existencias y debe decidir si comprar, cosechar o escoger un pedido alternativo válido.

**Microguion con tres momentos.**

- **Al pedir:** Elena: «Con pocos porotos también se puede hacer algo bueno».
- **Durante el servicio:** Chef: «Miremos qué tenemos antes de gastar».
- **Al recibir el plato:** Elena: «Te quedó una comida de temporada».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Recurrir al huerto. B) Visitar puesto comercial.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_porotos_granados` — Porotos Granados con Mazamorra.
- **Desbloqueo:** nivel 8 | **Estación:** Cocina | **Cocción base:** 19 segundos | **Venta:** 250 monedas del juego.
- **Descripción de asset:** Porotos frescos con choclo, zapallo y sofrito.
- **Ingredientes exactos declarados por RecipeSO:** ing_porotos ×2, ing_choclo_cocido ×1, ing_zapallo ×1, ing_cebolla_frita ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_porotos_granados.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_porotos_granados_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Revisar disponibilidad, conseguir porotos y choclo, preparar y servir el plato sin inventar stock.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Cadena farming-inventario-cocina con fallback viable.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Se anota una cosecha especialmente recordada.

**QA obligatorio `STORY-018`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 19. Una once en pleno invierno (`vdc_story_019`)

**Personajes:** Tomás. **Momento:** Franja de once. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Tomás escucha que varios clientes quieren comida de olla. Propone porotos con riendas como especial, sin obligar a todos a pedirlo.

**Problema jugable.** Los fideos configurados en el asset tienen un nombre técnico que no coincide con el plato tradicional; la UI debe mostrar la receta y su contenido real con honestidad.

**Microguion con tres momentos.**

- **Al pedir:** Tomás: «Hoy está para algo contundente, ¿no?».
- **Durante el servicio:** Chef: «Lo ofrecemos como especial si podemos prepararlo».
- **Al recibir el plato:** Tomás: «La gente agradece tener opciones».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Elegir plato del día. B) Mantener menú habitual.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_porotos_con_riendas` — Porotos con Riendas.
- **Desbloqueo:** nivel 9 | **Estación:** Cocina | **Cocción base:** 18 segundos | **Venta:** 240 monedas del juego.
- **Descripción de asset:** Porotos con tallarines, zapallo y longaniza.
- **Ingredientes exactos declarados por RecipeSO:** ing_porotos ×1, ing_fideos_ramen ×1, ing_zapallo ×1, ing_longaniza ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_porotos_con_riendas.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_porotos_con_riendas_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Seleccionar especial válido, reunir porotos y fideos configurados y atender pedidos concretos.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Especial del Chef voluntario y validación de datos culinarios.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El restaurante adquiere una costumbre de once.

**QA obligatorio `STORY-019`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 20. Lo que rinde la olla (`vdc_story_020`)

**Personajes:** Sofía. **Momento:** Servicio concurrido. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Sofía observa que una olla de lentejas puede servir a la clientela sin desperdiciar ingredientes.

**Problema jugable.** El jugador debe priorizar varias comandas con tiempos diferentes, sin saltarse reservas ni producir porciones fantasmas.

**Microguion con tres momentos.**

- **Al pedir:** Sofía: «No sirve correr si se te olvidan los pedidos».
- **Durante el servicio:** Ayudante: «Primero reviso los platos urgentes».
- **Al recibir el plato:** Sofía: «Hoy se notó que hubo orden».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Ordenar por paciencia. B) Ordenar por tiempo de preparación.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_lentejas_con_longaniza` — Lentejas con Longaniza.
- **Desbloqueo:** nivel 10 | **Estación:** Cocina | **Cocción base:** 17 segundos | **Venta:** 230 monedas del juego.
- **Descripción de asset:** Guiso caliente de lentejas, longaniza, arroz y zapallo.
- **Ingredientes exactos declarados por RecipeSO:** ing_lentejas ×1, ing_longaniza ×1, ing_arroz ×1, ing_zapallo ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_lentejas_con_longaniza.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_lentejas_con_longaniza_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar lentejas, utilizar el panel de comandas y completar dos servicios con el mismo plato solo si hay ingredientes.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Cola de pedidos ordenable y asignación por token único.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Sofía elogia el orden del turno.

**QA obligatorio `STORY-020`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO V — Sabores de quienes llegan
Visitantes de otras zonas de Chile llevan historias al restaurante; no se confunde ficción con geografía patrimonial.

#### 21. Desde la costa al valle (`vdc_story_021`)

**Personajes:** Visitante ficticia de la costa. **Momento:** Visita de mediodía. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una viajera cuenta que extraña un chupe de jaiba. El plato aporta diversidad a la carta sin convertir el entorno de Vicuña en ciudad costera.

**Problema jugable.** Hay que confirmar la disponibilidad de jaiba, horno y queso; la receta se desbloquea a un nivel avanzado.

**Microguion con tres momentos.**

- **Al pedir:** Viajera: «Vengo de la costa y me encantaría comer algo de allá».
- **Durante el servicio:** Chef: «Aquí podemos preparar nuestra versión si tenemos los ingredientes».
- **Al recibir el plato:** Viajera: «Qué bonito encontrar ese sabor tan lejos».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Preguntar origen del plato. B) Mostrar ingredientes reales.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_chupe_de_jaiba` — Chupe de Jaiba Gratinado.
- **Desbloqueo:** nivel 15 | **Estación:** Horno | **Cocción base:** 20 segundos | **Venta:** 310 monedas del juego.
- **Descripción de asset:** Preparación horneada de jaiba, pan, leche y queso.
- **Ingredientes exactos declarados por RecipeSO:** ing_jaiba ×2, ing_bread ×1, ing_leche ×1, ing_cheese ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_chupe_de_jaiba.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_chupe_de_jaiba_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Esperar nivel y estación requeridos, reunir productos y servir el chupe en mesa.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Cliente turista y desbloqueo de nivel alto.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Se agrega una historia de viaje ficticia al cuaderno.

**QA obligatorio `STORY-021`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 22. El caldillo esperado (`vdc_story_022`)

**Personajes:** Turista ficticio y Sofía. **Momento:** Almuerzo especial. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Un turista quiere probar un caldillo, mientras Sofía enseña a anticipar la demora de platos más elaborados.

**Problema jugable.** Un pedido con cocción larga compite con uno rápido; el jugador necesita comunicar el tiempo sin manipular la paciencia.

**Microguion con tres momentos.**

- **Al pedir:** Turista: «¿Tienen caldillo? Puedo esperar un poco».
- **Durante el servicio:** Sofía: «No prometamos tres minutos si la olla demora más».
- **Al recibir el plato:** Turista: «Gracias por avisar. Salió buenísimo».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Avisar tiempo previsto. B) Sugerir otro plato elegible.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_caldillo_de_congrio` — Caldillo de Congrio.
- **Desbloqueo:** nivel 13 | **Estación:** Cocina | **Cocción base:** 19 segundos | **Venta:** 270 monedas del juego.
- **Descripción de asset:** Caldo de congrio con tomate, cebolla y fondo.
- **Ingredientes exactos declarados por RecipeSO:** ing_congrio ×1, ing_tomate_picado ×1, ing_cebolla_picada ×1, ing_caldo ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_caldillo_de_congrio.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_caldillo_de_congrio_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar caldillo en cocina, mantener estimación visual y terminar el pedido.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Tiempo estimado de pedido; no altera límites de paciencia.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** La honestidad del servicio se registra como un buen recuerdo.

**QA obligatorio `STORY-022`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 23. La empanada de camino (`vdc_story_023`)

**Personajes:** Visitante ficticio. **Momento:** Tarde de tránsito. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una persona de paso pide una empanada de mariscos antes de continuar viaje.

**Problema jugable.** El pedido puede ser imposible si falta una estación de freidora o insumos; el jugador debe tener una salida sin castigo injusto.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «¿Alcanzo una empanada antes de seguir?».
- **Durante el servicio:** Ayudante: «La freidora está ocupada; comprobemos la espera».
- **Al recibir el plato:** Cliente: «Buen viaje empieza con buena comida».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Preparar pedido. B) Sugerir variante disponible.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_empanada_mariscos` — Empanada de Mariscos.
- **Desbloqueo:** nivel 12 | **Estación:** Freidora | **Cocción base:** 12 segundos | **Venta:** 210 monedas del juego.
- **Descripción de asset:** Empanada frita con mariscos y sofrito.
- **Ingredientes exactos declarados por RecipeSO:** ing_masa_amasada ×1, ing_mariscos ×1, ing_cebolla_frita ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_empanada_mariscos.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_empanada_mariscos_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Verificar receta desbloqueada, fritura y entrega correcta; ofrecer alternativa del menú si no es viable.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Cliente transitorio con tiempo acotado y fallback.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Queda una nota de alguien que pasó una sola vez.

**QA obligatorio `STORY-023`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 24. Cambio de planes (`vdc_story_024`)

**Personajes:** Marina y pareja ficticia. **Momento:** Once tardía. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Marina propone empanadas de camarón y queso. Una pareja considera cambiar el pedido antes de que se comience a cocinar.

**Problema jugable.** Modificar pedidos después de reservar ingredientes podría causar pérdidas o duplicaciones; el episodio prueba una ventana segura de cambio.

**Microguion con tres momentos.**

- **Al pedir:** Marina: «Si quieren variar, pregunten antes de echar a andar la cocina».
- **Durante el servicio:** Cliente: «¿Podemos cambiar de relleno antes de que partan?».
- **Al recibir el plato:** Marina: «Bien resuelto. Lo importante es dejar clara la comanda».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Aceptar cambio permitido. B) Mantener receta inicial.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_empanada_camaron_queso` — Empanada Camarón Queso.
- **Desbloqueo:** nivel 13 | **Estación:** Freidora | **Cocción base:** 11 segundos | **Venta:** 220 monedas del juego.
- **Descripción de asset:** Empanada con camarón y queso caliente.
- **Ingredientes exactos declarados por RecipeSO:** ing_masa_amasada ×1, ing_camaron ×1, ing_cheese ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_empanada_camaron_queso.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_empanada_camaron_queso_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Implementar confirmación de cambio solo antes de producción; si ya inició, conservar orden anterior y explicar.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Edición transaccional propuesta de pedidos, con versión simple sin cambio.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Marina valora la atención clara.

**QA obligatorio `STORY-024`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 25. Una cazuela al regreso (`vdc_story_025`)

**Personajes:** Familia ficticia. **Momento:** Regreso de paseo. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una familia regresa al local porque recuerda haber sido bien atendida. La cazuela tradicional les resulta ideal para conversar.

**Problema jugable.** El grupo ocupa la mesa completa y espera por pedidos individuales; un integrante no debe cobrar ni partir por los demás.

**Microguion con tres momentos.**

- **Al pedir:** Familia: «Volvimos porque la otra vez lo pasamos bien».
- **Durante el servicio:** Ayudante: «La mesa está reservada; atendamos a cada uno».
- **Al recibir el plato:** Familia: «Se agradece que todavía se acuerden».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Saludar como habituales. B) Atender con presentación neutral.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_cazuela` — Cazuela de Campo Tradicional.
- **Desbloqueo:** nivel 8 | **Estación:** Cocina | **Cocción base:** 18 segundos | **Venta:** 240 monedas del juego.
- **Descripción de asset:** Cazuela de vacuno con papa, choclo y zapallo.
- **Ingredientes exactos declarados por RecipeSO:** ing_vacuno_cocido ×1, ing_papa_cocida ×1, ing_choclo_cocido ×1, ing_zapallo ×1, ing_arroz ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_cazuela.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_cazuela_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Servir cazuela a quien corresponda, cerrar el grupo de forma íntegra y registrar memoria opcional.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Visitas recurrentes y ciclo grupal robusto.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El local registra su primera familia recurrente.

**QA obligatorio `STORY-025`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO VI — La once y las sobremesas
Los postres y las tardes de Vicuña invitan a escuchar, planificar y compartir sin apurar al jugador.

#### 26. Un vaso frente a la plaza (`vdc_story_026`)

**Personajes:** Cliente ficticio de paseo. **Momento:** Tarde cálida. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una persona pasea cerca de la plaza y entra a buscar mote con huesillos.

**Problema jugable.** El jugador debe cumplir el pedido real sin inventar una mecánica de calor que cambie el tiempo de receta de forma arbitraria.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «Un mote con huesillos estaría de lujo».
- **Durante el servicio:** Chef: «Tenemos que dejarlo listo con lo que corresponde».
- **Al recibir el plato:** Cliente: «Justo para esta tarde. Gracias».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Ofrecer mesa a la sombra. B) Preguntar si desea revisar carta.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_mote_huesillos` — Mote con Huesillos Helado.
- **Desbloqueo:** nivel 5 | **Estación:** Cocina | **Cocción base:** 11 segundos | **Venta:** 160 monedas del juego.
- **Descripción de asset:** Bebida/postre de mote y huesillos.
- **Ingredientes exactos declarados por RecipeSO:** ing_mote ×1, ing_huesillo ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_mote_huesillos.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_mote_huesillos_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar la receta disponible, servir y mostrar el icono real de la bebida.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Variante ambiental por franja y carta de bebidas.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cliente comenta un detalle ficticio de la tarde, sin describir un local real.

**QA obligatorio `STORY-026`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 27. Cuando llueve, se conversa (`vdc_story_027`)

**Personajes:** Vecina ficticia. **Momento:** Tarde lluviosa ficticia. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Una vecina pide sopaipillas pasadas mientras el restaurante escucha la lluvia.

**Problema jugable.** Los ingredientes incluyen zapallo lavado y chancaca, y el chef no debe saltar la preparación previa.

**Microguion con tres momentos.**

- **Al pedir:** Vecina: «Con esta lluvia, dan ganas de algo dulce».
- **Durante el servicio:** Ayudante: «El zapallo todavía falta prepararlo».
- **Al recibir el plato:** Vecina: «Me quedaría conversando toda la tarde».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Escuchar su historia breve. B) Volver a atender otras comandas.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_sopaipillas_pasadas` — Sopaipillas Pasadas.
- **Desbloqueo:** nivel 3 | **Estación:** Cocina | **Cocción base:** 12 segundos | **Venta:** 130 monedas del juego.
- **Descripción de asset:** Sopaipillas bañadas con chancaca.
- **Ingredientes exactos declarados por RecipeSO:** ing_flour_con_polvo ×1, ing_zapallo_lavado ×1, ing_chancaca ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_sopaipillas_pasadas.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_sopaipillas_pasadas_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Completar la cadena requerida, cocinar y servir antes de que venza el pedido.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Ambiente meteorológico de ficción; sin depender del clima real.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** La libreta registra una tarde lluviosa imaginada.

**QA obligatorio `STORY-027`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 28. Roscas para celebrar (`vdc_story_028`)

**Personajes:** Tomás y Amelia. **Momento:** Fiesta pequeña. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Amelia organiza una celebración sencilla y Tomás aconseja preparar roscas sin aumentar absurdamente el aforo.

**Problema jugable.** La freidora debe atender un pedido de postre mientras otros clientes esperan comida principal.

**Microguion con tres momentos.**

- **Al pedir:** Amelia: «Una celebración chica también se merece algo rico».
- **Durante el servicio:** Tomás: «Ojo con la cantidad, que después se echa a perder».
- **Al recibir el plato:** Amelia: «Qué gusto que nadie terminó corriendo».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Hacer tanda justa. B) Coordinar antes con el ayudante.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_roscas` — Roscas Dulces Tradicionales.
- **Desbloqueo:** nivel 6 | **Estación:** Freidora | **Cocción base:** 10 segundos | **Venta:** 155 monedas del juego.
- **Descripción de asset:** Roscas dulces de harina, huevo, leche y limón.
- **Ingredientes exactos declarados por RecipeSO:** ing_flour_con_polvo ×1, ing_egg ×1, ing_leche ×1, ing_lemon ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_roscas.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_roscas_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar roscas y completar las comandas de grupo con la cola correcta.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Encargo temporal repetible con recompensa narrativa única.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Se guarda un recuerdo de la fiesta.

**QA obligatorio `STORY-028`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 29. Una página manchada de leche (`vdc_story_029`)

**Personajes:** Sofía. **Momento:** Cierre de almuerzo. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Sofía encuentra una hoja del cuaderno con una receta de arroz con leche y comentarios borroneados.

**Problema jugable.** La historia invita a distinguir una receta registrada en los datos del juego de una preparación doméstica auténtica.

**Microguion con tres momentos.**

- **Al pedir:** Sofía: «Aquí alguien escribió algo más que ingredientes».
- **Durante el servicio:** Chef: «Capaz que haya guardado una tarde entera en esta página».
- **Al recibir el plato:** Sofía: «Anótalo con tus palabras; no hace falta adivinar las suyas».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Escribir recuerdo propio. B) Dejar la página sin completar.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_arroz_con_leche` — Arroz con Leche Cremoso.
- **Desbloqueo:** nivel 4 | **Estación:** Cocina | **Cocción base:** 12 segundos | **Venta:** 150 monedas del juego.
- **Descripción de asset:** Arroz cocido en leche azucarada.
- **Ingredientes exactos declarados por RecipeSO:** ing_arroz ×1, ing_leche ×2, ing_azucar ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_arroz_con_leche.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_arroz_con_leche_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar arroz con leche, servir a una persona y recoger una página marcada como ficción.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Colección narrativa con procedencia explícita.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cuaderno se convierte en un diario del restaurante.

**QA obligatorio `STORY-029`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 30. El horno y la calma (`vdc_story_030`)

**Personajes:** Amelia. **Momento:** Después del cierre. **Estado:** PROPUESTA. **Prioridad:** P1.

**Historia — presentación.** Amelia quiere probar una leche asada cuando la cocina ya está por cerrar.

**Problema jugable.** Si hay comensales presentes deben terminar su servicio, pero no pueden entrar nuevos mientras el local cierra.

**Microguion con tres momentos.**

- **Al pedir:** Amelia: «No se apuren por mí; el horno tiene su tiempo».
- **Durante el servicio:** Ayudante: «Cerramos la entrada, no dejamos a nadie sin atender».
- **Al recibir el plato:** Amelia: «Gracias por quedarse hasta que terminamos».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Cerrar admisión. B) Terminar todas las mesas.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_leche_asada` — Leche Asada Casera.
- **Desbloqueo:** nivel 5 | **Estación:** Horno | **Cocción base:** 15 segundos | **Venta:** 180 monedas del juego.
- **Descripción de asset:** Leche, huevos y caramelo horneados.
- **Ingredientes exactos declarados por RecipeSO:** ing_leche ×2, ing_egg ×2, ing_azucar ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_leche_asada.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_leche_asada_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Hornear la receta para cliente admitido, completar pago y comprobar cierre sin expulsiones.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Máquina de estados Opening/Open/Closing/Closed.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Amelia destaca que un buen local sabe cerrar con calma.

**QA obligatorio `STORY-030`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO VII — Feria de sabores
El local explora una carta variada y descubre que los platos populares y la identidad regional pueden convivir.

#### 31. La visita de la feria (`vdc_story_031`)

**Personajes:** Turista gastronómico ficticio. **Momento:** Feria gastronómica. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Un visitante pregunta por una hamburguesa: el chef quiere demostrar que la carta variada no borra el origen del restaurante.

**Problema jugable.** El restaurante podría recomendar un plato que no tiene ingredientes; el sistema debe ofrecer solo opciones viables.

**Microguion con tres momentos.**

- **Al pedir:** Turista: «¿También hacen hamburguesas?».
- **Durante el servicio:** Chef: «Tenemos varias cosas; te cuento qué podemos preparar».
- **Al recibir el plato:** Turista: «Me gustó que hubiera dónde elegir».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Destacar carta regional. B) Enseñar opciones variadas.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_burger` — Hamburguesa Clásica.
- **Desbloqueo:** nivel 1 | **Estación:** Parrilla | **Cocción base:** 12 segundos | **Venta:** 130 monedas del juego.
- **Descripción de asset:** Hamburguesa con queso, lechuga y mayonesa.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_vacuno_asado ×1, ing_cheese ×1, ing_lettuce ×1, ing_mayonesa ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_burger.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/16_burger_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Cocinar hamburguesa desde ingredientes correctos y registrar la venta.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Reseña contextual según servicio real.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cliente deja una reseña sobre variedad, no un puntaje inventado.

**QA obligatorio `STORY-031`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 32. Algo sencillo, bien hecho (`vdc_story_032`)

**Personajes:** Cliente impaciente ficticio. **Momento:** Tarde de alta demanda. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Un cliente pide un hot dog y cree que un plato rápido siempre debe llegar instantáneamente.

**Problema jugable.** Aunque el tiempo base es corto, la parrilla puede estar ocupada; no se pueden teletransportar platos a mesa.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «Uno sencillo, ojalá salga prontito».
- **Durante el servicio:** Ayudante: «La parrilla está llena. Te digo cuál sigue».
- **Al recibir el plato:** Cliente: «Al final se agradece que llegue bien».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Priorizar tiempo crítico. B) Mantener secuencia de estaciones.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_hotdog` — Hot Dog Americano.
- **Desbloqueo:** nivel 1 | **Estación:** Parrilla | **Cocción base:** 10 segundos | **Venta:** 110 monedas del juego.
- **Descripción de asset:** Hot dog con vienesa y salsa.
- **Ingredientes exactos declarados por RecipeSO:** ing_bread ×1, ing_vienesa_asada ×1, ing_sauce ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_hotdog.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/56_hotdog_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Cumplir comanda con el temporizador real; si el cliente se retira, liberar reservas y no cobrar.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Priorización por riesgo real, sin garantía artificial.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El ayudante aprende a estimar urgencias sin prometer milagros.

**QA obligatorio `STORY-032`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 33. Para compartir en la mesa (`vdc_story_033`)

**Personajes:** Grupo de amigos ficticio. **Momento:** Tarde de feria. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Un grupo decide acompañar sus platos con papas fritas y ocupar una mesa.

**Problema jugable.** Dos personas pueden pedir lo mismo; es crucial no confundir su comanda ni contar un plato dos veces.

**Microguion con tres momentos.**

- **Al pedir:** Cliente: «Para mí unas papitas, que las compartimos».
- **Durante el servicio:** Ayudante: «Las porciones están separadas por pedido».
- **Al recibir el plato:** Cliente: «Nadie se quedó mirando el plato del otro».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Añadir nota de compartir. B) Servir por identidad de pedido.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_fries` — Papas Fritas Crujientes.
- **Desbloqueo:** nivel 1 | **Estación:** Freidora | **Cocción base:** 8 segundos | **Venta:** 80 monedas del juego.
- **Descripción de asset:** Papas fritas con ketchup.
- **Ingredientes exactos declarados por RecipeSO:** ing_papa_frita ×2, ing_ketchup ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_fries.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/45_frenchfries_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar las porciones reales y confirmar correspondencia entre servicio, mesa y pagos.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Dos pedidos idénticos, dos destinatarios y cobros idempotentes.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** La mesa recibe una memoria grupal positiva.

**QA obligatorio `STORY-033`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 34. Noche de pizza en la Villa (`vdc_story_034`)

**Personajes:** Amelia. **Momento:** Cena de evento. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Amelia anuncia una noche temática ficticia en el local sin afirmar que exista una feria real en una fecha concreta.

**Problema jugable.** El horno tiene capacidad finita y los invitados piden pizzas en distintos momentos.

**Microguion con tres momentos.**

- **Al pedir:** Amelia: «No necesitamos un evento gigante, solo una buena noche».
- **Durante el servicio:** Ayudante: «Anoto cada pizza por separado».
- **Al recibir el plato:** Amelia: «Salió bonito y nadie quedó sin cenar».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Reservar estación con anticipación. B) Ajustar menú recomendado.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_pizza` — Pizza Margarita.
- **Desbloqueo:** nivel 1 | **Estación:** Horno | **Cocción base:** 20 segundos | **Venta:** 190 monedas del juego.
- **Descripción de asset:** Pizza con salsa y queso.
- **Ingredientes exactos declarados por RecipeSO:** ing_dough ×1, ing_sauce ×1, ing_cheese ×2.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_pizza.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/82_pizza_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Organizar pedidos escalonados, hornear y entregar sin desbordar el mostrador.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Planificación de estación y evento pequeño.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Una fotografía del local queda como recuerdo visual opcional.

**QA obligatorio `STORY-034`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 35. La reseña del crítico (`vdc_story_035`)

**Personajes:** Crítico gastronómico ficticio. **Momento:** Día de evaluación. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Un crítico visita el local, pide un bife y evalúa consistencia, limpieza y trato, no una velocidad imposible.

**Problema jugable.** La presión del crítico no debe bloquear el juego ni reducir artificialmente toda la paciencia del salón.

**Microguion con tres momentos.**

- **Al pedir:** Crítico: «No busco el plato más caro. Quiero uno bien hecho».
- **Durante el servicio:** Chef: «Vamos a tratarlo como a cualquier cliente».
- **Al recibir el plato:** Crítico: «Se nota cuando una cocina trabaja con orden».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Explicar origen ficticio del plato. B) Dejar que hable el servicio.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_steak` — Bife de Lomo Jugoso.
- **Desbloqueo:** nivel 1 | **Estación:** Parrilla | **Cocción base:** 16 segundos | **Venta:** 220 monedas del juego.
- **Descripción de asset:** Bife con papas asadas.
- **Ingredientes exactos declarados por RecipeSO:** ing_vacuno_asado ×2, ing_papa_asada ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_steak.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/96_steak_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar bife, servir, cobrar y calcular reseña a partir de eventos observados.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Calidad de servicio en vez de juicio aleatorio.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Sofía comenta la reseña, positiva o constructiva según resultado.

**QA obligatorio `STORY-035`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


### ACTO VIII — La mesa del barrio
La campaña cierra con una jornada en la que cada visitante deja algo más que monedas: un recuerdo del restaurante.

#### 36. Un sabor que llega de lejos (`vdc_story_036`)

**Personajes:** Visitante ficticia. **Momento:** Encuentro cultural. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Una viajera comparte su gusto por los rolls de salmón y anima al chef a aprender recetas de otra tradición culinaria.

**Problema jugable.** El jugador debe respetar los ingredientes del asset; no presentar la receta simplificada del juego como una preparación auténtica completa.

**Microguion con tres momentos.**

- **Al pedir:** Viajera: «En mi casa comemos distinto; me gusta probar versiones nuevas».
- **Durante el servicio:** Chef: «Acá hacemos una versión de juego con lo que tenemos».
- **Al recibir el plato:** Viajera: «Lo rico es poder conversar de sabores».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Preguntar por diferencias. B) Presentar menú completo.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_sushi` — Rolls de Salmón.
- **Desbloqueo:** nivel 1 | **Estación:** Cocina | **Cocción base:** 15 segundos | **Venta:** 210 monedas del juego.
- **Descripción de asset:** Rolls de salmón con arroz y nori.
- **Ingredientes exactos declarados por RecipeSO:** ing_salmon ×1, ing_arroz ×1, ing_nori ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_sushi.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/98_sushi_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Preparar sushi según datos reales del juego, servir y registrar visita de sabor internacional.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Diversidad de carta con nota de autenticidad.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cuaderno añade una entrada marcada como interpretación culinaria del videojuego.

**QA obligatorio `STORY-036`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 37. El caldo que reúne (`vdc_story_037`)

**Personajes:** Viajero ficticio. **Momento:** Atardecer frío. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Un viajero pide ramen después de un día de trabajo y cuenta una anécdota inventada sobre compartir sopa.

**Problema jugable.** El ramen usa ingredientes ya cocidos en su grafo, pero el pedido puede chocar con una estación de cocina ocupada.

**Microguion con tres momentos.**

- **Al pedir:** Viajero: «Hoy solo quiero sentarme frente a un caldo calentito».
- **Durante el servicio:** Ayudante: «Terminamos una olla y partimos con la tuya».
- **Al recibir el plato:** Viajero: «Qué descanso. Gracias por el espacio».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Escuchar comentario. B) Dejar servir primero el pedido anterior.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_ramen` — Ramen Tradicional.
- **Desbloqueo:** nivel 1 | **Estación:** Cocina | **Cocción base:** 16 segundos | **Venta:** 185 monedas del juego.
- **Descripción de asset:** Ramen de cerdo, huevo, fideos y caldo.
- **Ingredientes exactos declarados por RecipeSO:** ing_cerdo_asado ×1, ing_huevo_cocido ×1, ing_fideos_ramen ×1, ing_caldo ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_ramen.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/87_ramen_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Reunir caldo, cerdo, huevo y fideos configurados y terminar una comanda real.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Orden de cocina y estados WaitingFood/Eating.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Se registra una noche tranquila del restaurante.

**QA obligatorio `STORY-037`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 38. Desayuno de otra parte (`vdc_story_038`)

**Personajes:** Turista ficticia. **Momento:** Mañana de feria. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Una visitante solicita waffles con frutas y el chef observa que el desayuno puede convivir con recetas tradicionales.

**Problema jugable.** El plato debe respetar fresa, plátano, masa y leche del asset; no se agrega una estación de waffle inexistente.

**Microguion con tres momentos.**

- **Al pedir:** Turista: «¿Y algo dulce para empezar el día?».
- **Durante el servicio:** Chef: «Te muestro qué tenemos preparado».
- **Al recibir el plato:** Turista: «Un buen desayuno te cambia la mañana».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Proponer especial de desayuno. B) Dejar carta disponible.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_waffle` — Waffles con Frutas.
- **Desbloqueo:** nivel 1 | **Estación:** Cocina | **Cocción base:** 10 segundos | **Venta:** 125 monedas del juego.
- **Descripción de asset:** Waffles con fruta y leche.
- **Ingredientes exactos declarados por RecipeSO:** ing_dough ×1, ing_strawberry ×1, ing_banana ×1, ing_leche ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_waffle.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/102_waffle_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Seleccionar receta a nivel real, cocinar en estación indicada y servir con UI de tiempo clara.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Franjas horarias como preferencia, nunca prohibición total.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El menú de desayuno adquiere una nueva opción visual.

**QA obligatorio `STORY-038`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 39. El pie y la primera foto (`vdc_story_039`)

**Personajes:** Elena. **Momento:** Último acto. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Elena ve una imagen antigua ficticia del restaurante cuando apenas había dos mesas. Propone un pie de manzana para celebrarlo.

**Problema jugable.** El horno se ocupa justo cuando aparece una comanda urgente; el chef debe decidir cómo ordenar el turno sin cancelar pedidos.

**Microguion con tres momentos.**

- **Al pedir:** Elena: «Mira cómo se veía este lugar cuando partiste».
- **Durante el servicio:** Chef: «Y todavía nos quedan cosas por aprender».
- **Al recibir el plato:** Elena: «Por eso vale la pena guardar una foto».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Elegir foto del antes. B) Tomar foto del estado actual.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_apple_pie` — Pie de Manzana Horneado.
- **Desbloqueo:** nivel 1 | **Estación:** Horno | **Cocción base:** 18 segundos | **Venta:** 175 monedas del juego.
- **Descripción de asset:** Pie de masa y manzanas horneadas.
- **Ingredientes exactos declarados por RecipeSO:** ing_dough ×1, ing_apple ×3.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_apple_pie.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/06_apple_pie_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Hornear pie, completar servicio y guardar un hito visual no duplicable de la evolución del local.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Hitos antes/después opcionales, sin capturar datos externos.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** Se incorpora una imagen al álbum de recuerdos si el sistema P2 existe.

**QA obligatorio `STORY-039`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---

#### 40. La última página no está en blanco (`vdc_story_040`)

**Personajes:** El barrio y Sofía. **Momento:** Celebración final. **Estado:** PROPUESTA. **Prioridad:** P2.

**Historia — presentación.** Vecinos ficticios y comerciantes se reúnen en el restaurante para una jornada pequeña. El pie de limón es el plato que cierra el cuaderno.

**Problema jugable.** El jugador no debe estar obligado a alcanzar todos los coleccionables; si un capítulo está pendiente, puede vivir la celebración como evento normal sin cierre definitivo.

**Microguion con tres momentos.**

- **Al pedir:** Sofía: «Leí el cuaderno. Habla más de personas que de recetas».
- **Durante el servicio:** Chef: «Entonces la última página la escribimos con lo que pase hoy».
- **Al recibir el plato:** Vecinos: «Nos vemos la próxima. Este lugar ya se siente del barrio».
- **Si abandona:** Cliente: «No alcancé a esperar, vuelvo otro día».

**Elecciones de tono (opcionales, sin alterar recursos):** A) Agradecer a los vecinos. B) Mirar el restaurante en silencio.

**Receta del juego — datos realmente existentes.**

- **ID y nombre:** `rec_lemon_pie` — Pie de Limón Merengado.
- **Desbloqueo:** nivel 1 | **Estación:** Horno | **Cocción base:** 16 segundos | **Venta:** 165 monedas del juego.
- **Descripción de asset:** Pie de limón con huevo.
- **Ingredientes exactos declarados por RecipeSO:** ing_dough ×1, ing_lemon ×3, ing_egg ×1.
- **ScriptableObject:** `Assets/_Projet/Resources/Recipes/rec_lemon_pie.asset`.
- **Imagen de plato existente:** `Assets/_Projet/Art/Food/InUse/PreparedDishes/64_lemonpie_dish.png`.

**Secuencia de juego sugerida.**

1. Validar nivel, estaciones y la disponibilidad real de la receta. No forzar un pedido imposible.
2. Presentar un diálogo breve; crear una comanda auténtica ligada a un cliente y mesa.
3. Completar un turno real, servir el pie a su cliente, cobrar, cerrar sin expulsar a nadie y habilitar epílogo opcional.
4. Mostrar el progreso y la paciencia real, con alertas no invasivas. Entregar y cobrar una sola vez.
5. Registrar el recuerdo solo después de un servicio pagado, no después de cocinar una porción sin dueño.

**Mecánica destacada:** Epílogo opcional idempotente y modo libre.

**Si algo sale mal.** Si el pedido caduca o el cliente sale, desactivar la entrega y liberar reservas; permitir reintento de la historia con una futura visita sin dar recompensas duplicadas.

**Consecuencia narrativa.** El cuaderno termina abierto: el modo libre continúa sin borrar historia ni partidas.

**QA obligatorio `STORY-040`:** probar desbloqueo correcto, cliente/grupo válido, receta y plato asignados, paciencia, abandono sin pago, éxito sin doble recompensa, guardado/carga, y ruta sin bloqueos.

---


## Contratos y arquitectura recomendada

**Código ya presente:** `RecipeSO`, `CustomerController`, `CustomerSO`, `Table.DinerOrderInfo`, `CustomerManager`, `DeliveryCounter`, `QuestManager`, `SaveManager`, `GameEvents.OnCustomerOrdered`, `GameEvents.OnCustomerServed`, `RecipeManager`, `WorkerController`.

**Sistemas nuevos propuestos:** `StoryEpisodeSO` (autoría de episodios), `StoryEpisodeService` (escucha de eventos y estado), `CustomerMemoryService` (solo NPC ficticios recurrentes), `VillageNotebookUI` (lista de páginas), `RestaurantOrderBoardUI` (comandas visibles, sin segundo timer) y, opcionalmente, `RestaurantReviewService` (reseñas basadas en eventos). Son nombres de arquitectura sugeridos; no afirmar que existen en el código actual.

### Máquina de estados sugerida para episodios

`Locked → Offered → Accepted → OrderRegistered → Preparing → Served → Paid → Completed` o `FailedRecoverable`; cancelar cliente deja reserva y pedido liberados. Los estados narrativos no reemplazan `CustomerState`.

### Definición de terminado (DoD)

- [ ] Archivo de datos válido, `story_id` único y sin referencias rotas.
- [ ] Receta y sprites enlazados por referencias de Unity sin editar GUID ni duplicar imágenes.
- [ ] Episodio ejecutado en Play Mode desde partida nueva y desde partida guardada.
- [ ] Texto de diálogo legible en móvil vertical y horizontal; accesible y omisible.
- [ ] No hay pedidos imposibles, teletransporte, pérdida de inventario ni cobro doble.
- [ ] Captura, Unity log, GUID/versiones, script de prueba y resultado PASS/FAIL persistentes.
- [ ] Revisión visual de usuario antes de aprobación editorial.

### Riesgos concretos detectados

- **`rec_asado_parrillero`:** el YAML incorpora un GUID de ingrediente `b730c0d45e6f7a8b0c9d8e7f6a5b4c32` cuya ruta no quedó resuelta en esta auditoría; Unity debe comprobar que la referencia no está rota antes de habilitar el capítulo 08.
- **`rec_porotos_con_riendas`:** su YAML referencia `ing_fideos_ramen`; mantener lo que existe y abrir tarea editorial para decidir si debe haber ingrediente local específico.
- **Imágenes numeradas:** diez recetas usan PNG de nombres no canónicos (`06_apple_pie_dish.png`, etc.). No renombrar ni mover sin migración de referencias.
- **Recetas internacionales:** su denominación es la del contenido del videojuego y no una garantía de autenticidad culinaria.
- **Compatibilidad:** varios ingredientes son procesados (`ing_vienesa_cocida`, `ing_choclo_pastelera`, etc.); no permitir preparación instantánea desde ingredientes crudos si el grafo de producción no existe o la estación está ausente.

## Procedencia

- Fuente técnica: árbol de archivos del repositorio GitHub, revisión main 91d471121462fa263889e31c4a6cc24ad090fa3b.
- Diseño narrativo base: `Assets/_Projet/Documentation/PlanIntegral2026/documentacion/02_BIBLIA_NARRATIVA_Y_MISIONES.md` y `10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md`; ambas contienen propuestas no canónicas.
- Código de referencia: `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs`, `CustomerController.cs`, `Table.cs`, `GameEvents.cs`, `QuestManager.cs`.
- Las cuarenta rutas a imágenes ya existen en el repositorio; no se descargaron los PNG binarios por limitación de extracción del conector.
