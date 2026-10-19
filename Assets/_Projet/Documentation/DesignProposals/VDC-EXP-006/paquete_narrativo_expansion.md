# VDC-EXP-006-DEL — Paquete narrativo de expansión

**Fecha/hora UTC de autoría:** 2026-10-19T06:55:55Z
**Baseline:** `91d471121462fa263889e31c4a6cc24ad090fa3b`
**Tarjeta:** `VDC-EXP-006-DEL` — Paquete narrativo de expansión (`DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md` §4)
**Estado:** PROPUESTA DELEGADA (subagente OpenCode – dirección interina); revisión/aceptación PENDIENTES
**Carpeta de escritura:** `Assets/_Projet/Documentation/DesignProposals/VDC-EXP-006/` (única carpeta tocada; sin Unity; sin commit/push)
**Contenido:** 3 clientes ficticios, 6 momentos de comanda, 5 páginas de cuaderno, 2 encargos cruzados, 12 reseñas, 6 mensajes y 8 titulares de radio.

**Fuentes consultadas.** `Assets/_Drop/Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` (MX-01/02/06/07/10/12; VC-E04/05/06/12/13/14/18/20/21; §5.2); `Assets/_Projet/Documentation/DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md` §2/§3/§4; `Assets/_Projet/Documentation/ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md`; `Assets/_Drop/Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md` (HU-002, HU-009, HU-010, HU-018, §4.1); `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md`; catálogo real en `Assets/_Projet/Resources/` (recetas, comerciantes, quests, cultivos, clientes); `AI_SESSION_LOG.md` solo para estilo de fecha UTC.

## 0. Convenciones, categorías y reglas de uso

- **`FICTION`**: texto, recuerdo, autor o nombre creados por autoría para el videojuego. No representa personas reales ni hechos patrimoniales.
- **`DOCUMENTED`**: hecho, flag o flujo verificable en el repositorio (se cita la fuente). Un hecho `DOCUMENTED` puede respaldar un texto `FICTION`; nunca al revés.
- Todo el contenido es **authored**: se prohíbe generarlo con IA en runtime (§4.1 del documento de pedidos; regla 4 del documento de expansión).
- Variables entre llaves se reemplazan al mostrar con datos reales de la partida (`{recipeName}`, `{tableLabel}`; `{playerName}` queda `PENDIENTE_CONFIRMAR`). Cada pieza indica su `requirementID` y su condición de disparo.
- IDs propios con prefijo `vc_`: no se reutilizan `quest_<comerciante>_01..03` ni `vdc_story_###`, no se renombran assets y no se usan nombres de Friends reales (`worker_helper` / `npc_tomas` quedan fuera de este paquete).
- Los clientes ficticios no llevan biografía de Friends ni datos personales: solo conducta de visita, voz corta y condición. Memoria futura solo por servicio pagado y clave de ficción estable (nunca `GetInstanceID`).
- Toda pieza es **omitible**, no pausa la simulación ni bloquea cocina/servicio (VC-E06, QA-E19, regla 7 del paquete de 40 historias). Los avisos respetan máximo una activación por umbral, pedido o turno.
- Recompensas: por defecto solo texto/recuerdo. Cualquier moneda o XP requiere aprobación de balance y se marca `[BALANCE_PENDIENTE]`; nada se otorga dos veces.
- Menciones territoriales: la Vicuña del juego es ambientación de ficción. No se afirman emisoras, comercios ni hechos históricos reales, y no se atribuyen textos a personas reales (Gabriela Mistral incluida) en ninguna pieza.

## 1. Tres clientes ficticios seguros

### 1.1. `vc_ficticio_norma_vecina` — Norma, la vecina del huerto

- **Tipo:** cliente ficticio recurrente. **Categoría:** `FICTION` (identidad y voz); conducta apoyada en flujos `DOCUMENTED`.
- **Arquetipo:** vecina tranquila de barrio; afinidad conductual con `cust_normal` (customer real en `Resources/Customers`).
- **requirementID:** `VC-E04`, `MX-01`, `VDC-ATR-013`.
- **Condición de aparición:** entra al pool normal de `CustomerManager` como cualquier comensal; queda excluida si en la partida es Player o Helper activo. No se instancia en cocina.
- **Líneas de voz (es-CL, authored):**
  - `Arrival`: «Buenas, ¿se puede pasar? Vengo de la feria y ando con hambre.»
  - `Order`: «¿Me preparas una {recipeName}? Me tinca algo fresquito.»
  - `Served`: «Se ve rico, gracias. Se nota que hay cariño en la cocina.»
- **Rasgo de visita:** si hay una receta ordenable con ingrediente de huerto (por ejemplo `rec_ensalada_chilena` o `rec_tomatican`), la prefiere; si no, pide del menú general. Comenta la decoración solo si cambió desde su visita anterior.
- **Notas de engine:** la preferencia se resuelve al momento del pedido con las reglas vigentes de `CustomerController` y la noción de receta realmente ordenable citada por el paquete de 40 historias (`RecipeManager.IsRecipeOrderable`; firma exacta `PENDIENTE_CONFIRMAR`). Memoria persistente solo cuando exista contrato aprobado (`regularCustomers`, `PENDIENTE_CONFIRMAR` en `SaveData`).

### 1.2. `vc_ficticio_rodrigo_trabajador` — Rodrigo, el trabajador de paso

- **Tipo:** cliente ficticio. **Categoría:** `FICTION`.
- **Arquetipo:** apurado respetuoso, según conducta `cust_impatient` (real); sin historia personal de ningún tipo.
- **requirementID:** `VC-E04`, `HU-009`, `MX-01`.
- **Condición de aparición:** pool normal; más probable en franja de almuerzo de `WorldClockManager`; nunca sustituye al ayudante.
- **Líneas de voz (es-CL, authored):**
  - `Order`: «Un italiano, por favor. Ando con el tiempo justo, pero tranquilo.»
  - `WaitingUrgent`: «Disculpa, ¿cómo va lo mío? Es que voy con los minutos contados.»
  - `LeavingAngry`: «Pucha, no alcanzo a esperar. Será para otra vez.»
- **Rasgo de visita:** tiende a recetas de cocción breve que estén ordenables (`rec_completo_italiano`, `rec_ave_palta` como ejemplos del catálogo real). No se le extiende paciencia (ADR-ORDER-04) y su retirada sigue la penalización única existente.
- **Notas de engine:** sus líneas pertenecen al mismo catálogo authored del punto 2; prioridad historia → arquetipo → general (§4.1). Sin promesas de memoria si el dato no está guardado (HU-018).

### 1.3. `vc_ficticio_josefa_estudiante` — Josefa, la estudiante de la once

- **Tipo:** cliente ficticio. **Categoría:** `FICTION`.
- **Arquetipo:** tranquila de media tarde; afinidad con `cust_normal`.
- **requirementID:** `VC-E04`, `HU-009`, `HU-018`.
- **Condición de aparición:** pool normal; más probable en la franja de once del reloj del mundo (`OnMealIntervalChanged`). Sin exigir día real ni conexión.
- **Líneas de voz (es-CL, authored):**
  - `Arrival`: «¿Me haces una {recipeName}? Ando estudiando desde temprano.»
  - `WaitingSoft`: «Sin apuro, cuando puedas. Igual se está bien aquí.»
  - `Served`: «Gracias. La próxima vez vengo con más calma.»
- **Rasgo de visita:** si hay planes de once ordenables (`rec_mote_huesillos`, `rec_arroz_con_leche` o una bebida real de la carta), los comenta al pedir; nunca exige una receta no ordenable.
- **Notas de engine:** es la pieza más parecida a la clienta de `vdc_story_004` (estudiante ficticia del paquete de 40 historias); se registra como posible duplicado en §10 para decisión de dirección.

## 2. Seis momentos de comanda (authored, sin IA en runtime)

Reglas comunes: un momento muestra **una línea** en runtime; cada línea es opcional y no interrumpe el servicio. Catálogo destino propuesto: `CustomerDialogueSO` con evento, arquetipo, etiquetas y prioridad (§4.1); anti-repeat por sesión. `requirementID` base de la sección: `VC-E06`.

### 2.1. `vc_moment_01_llegada` — evento `Arrival`

- **Línea base:** «Buenas, ¿hay mesa? Vengo con harta hambre.»
- **Variante de grupo:** «Nosotros vamos a pedir por separado, gracias.»
- **Condición de disparo:** cliente recién registrado en mesa, antes de existir pedido efectivo (estado previo a `WaitingForFood`). `requirementID`: `VC-E06`, `HU-016`.
- **Nota de engine:** texto breve sobre el personaje; no pausa. Al elegir arquetipo se aplica la prioridad historia → arquetipo → general; si el catálogo final extiende `CustomerSO` en lugar de un SO nuevo, se marca `PENDIENTE_CONFIRMAR`.

### 2.2. `vc_moment_02_pedido` — evento `Order`

- **Línea base:** «¿Me preparas {recipeName}? Suena rico.»
- **Variante gourmet:** «Hoy quisiera probar tu {recipeName}.»
- **Condición de disparo:** `OnCustomerOrdered` con `orderedDish` vigente; la frase debe nombrar exactamente esa receta (QA: ninguna línea dice "hamburguesa" si la receta es un completo). `requirementID`: `HU-002`, `VC-E06`.
- **Nota de engine:** usa `{recipeName}` real; máximo 1–2 líneas; jamás inventa platos ni recompensas.

### 2.3. `vc_moment_03_espera_tranquila` — evento `WaitingSoft`

- **Línea base:** «Sin apuro, aquí espero.»
- **Variante curiosa:** «¿Le falta mucho a mi pedido? Solo por saber.»
- **Condición de disparo:** cruce del 60% de `currentPatience`, una sola vez por pedido. `requirementID`: `HU-010`, `VC-E06`.
- **Nota de engine:** detectar cruces, no comparar igualdad de floats; sin audio obligatorio; accesible y omitible.

### 2.4. `vc_moment_04_espera_urgente` — evento `WaitingUrgent`

- **Línea base (30%):** «Disculpa, ¿cómo va lo mío?»
- **Variante (10%):** «Ojalá no se pierda el punto del plato.»
- **Condición de disparo:** cruces del 30% y del 10% de `currentPatience`, máximo una activación por umbral y pedido. `requirementID`: `HU-010`, `HU-006`, `VC-E06`.
- **Nota de engine:** la urgencia visible sigue siendo la burbuja/contador real (`mm:ss` desde `currentPatience`); el momento es solo texto/ícono discreto.

### 2.5. `vc_moment_05_servido` — evento `Served`

- **Línea base:** «¡Gracias! Se ve bueno; ahora sí.»
- **Variante con memoria ficticia** (solo si el dato existe guardado): «La vez pasada también estuvo rico; sigan así.»
- **Condición de disparo:** `OnDishDelivered` / `OnCustomerServed` con el plato correcto, antes de comer y pagar una sola vez. `requirementID`: `HU-011`, `VC-E05`.
- **Nota de engine:** no revive tickets cancelados ni duplica cobro; la variante de memoria no menciona nada que no esté registrado (VC-E05).

### 2.6. `vc_moment_06_abandono` — evento `LeavingAngry`

- **Línea base:** «Pucha, tengo que irme. Será para otra.»
- **Variante impaciente:** «Ya esperé bastante. Hasta luego.»
- **Condición de disparo:** `currentPatience` llega a 0; cancelación y liberación de reservas una sola vez; retirada grupal atómica vigente (ADR-ORDER-02). `requirementID`: `HU-011`, `VC-E06`.
- **Nota de engine:** una única penalización; el plato ya preparado permanece según política de mostrador; no se cobra el pedido abandonado.

## 3. Cinco páginas del cuaderno sin portada

Reglas comunes: cuaderno optativo, marcado como ficción; cada página mezcla un **recuerdo `FICTION`** y un **dato culinario `DOCUMENTED`** del propio videojuego (datos reales del `RecipeSO` correspondiente, sin inventar cifras). Claves idempotentes propias `vc_nota_01..05`; persistencia propuesta `unlockedNotebookPages` (`PENDIENTE_CONFIRMAR`; requiere ADR y migración). Nunca se afirma que el cuaderno sea documento histórico ni se atribuye a personas reales. `requirementID` base: `VC-E13`, `VC-E14`, `MX-06`, `VDC-ATR-011`.

### 3.1. Página 1 — `vc_nota_01` — "La primera vez que llenamos la despensa"

- **Recuerdo (`FICTION`):** «La primera compra no llenó ni una repisa: unas verduras de Elena y una bolsa de harina de Tomás. / Igual alcanzó para abrir. / Ese día aprendimos que la despensa se llena cocinando, no comprando.»
- **Condición de desbloqueo:** primera compra pagada a cualquier comerciante real (`VendorController` + descuento de oro una sola vez).
- **Dato culinario (`DOCUMENTED`):** la página registra el nombre real de la receta preparada esa semana, tomado del `RecipeSO` vigente.

### 3.2. Página 2 — `vc_nota_02` — "El primer plato que salió de la cocina"

- **Recuerdo (`FICTION`):** «Nadie aplaudió. / Pero una clienta pagó, dijo gracias y se fue contenta. / Esa tarde la cocina dejó de ser un cuarto y pasó a ser el corazón del local.»
- **Condición de desbloqueo:** primera receta `rec_*` servida a un cliente y **pagada** (servicio efectivo; no basta cocinar, regla 4 del paquete de 40 historias).
- **Dato culinario (`DOCUMENTED`):** ingredientes, estación, tiempo y precio reales de esa receta según su `RecipeSO`.

### 3.3. Página 3 — `vc_nota_03` — "La cuadra empezó a conversar"

- **Recuerdo (`FICTION`):** «Un día el panadero preguntó por el huerto, y el carnicero ofreció un corte. / Nos dimos cuenta de que la cuadra se hablaba entre sí. / Nosotros solo pusimos la mesa.»
- **Condición de desbloqueo:** primer arco de comerciante completado (`OnQuestCompleted` sobre un `quest_<comerciante>_01..03` existente); no crea quests, NPC ni recompensas propias.
- **Dato culinario (`DOCUMENTED`):** la página cita la receta real desbloqueada o usada al cerrar ese arco.

### 3.4. Página 4 — `vc_nota_04` — "Un turno que cerró completo"

- **Recuerdo (`FICTION`):** «Cerramos con las sillas tibias y ningún pedido perdido. / Afuera todavía quedaba luz. / Guardamos este día para los turnos difíciles.»
- **Condición de desbloqueo:** cierre de turno (`RestaurantOperatingManager`) con al menos 1 pedido servido y 0 abandonos, según tickets finales (VC-E03). Sin premio económico.
- **Dato culinario (`DOCUMENTED`):** listado de las recetas realmente servidas y pagadas en ese turno, desde el resumen real (VDC-EXP-002).

### 3.5. Página 5 — `vc_nota_05` — "Lo que dio la huerta"

- **Recuerdo (`FICTION`):** «Del cajón a la olla; de la olla a la mesa. / La huerta también cocina, solo que más despacio. / Anotamos la primera cosecha que llegó a un plato.»
- **Condición de desbloqueo:** primera cosecha real (`OnCropHarvested`, cultivo `crop_*` de `FarmingManager`) seguida de un plato servido y pagado que use ese ingrediente. Si el cruce cosecha → plato no está instrumentado, la bandera queda `PENDIENTE_CONFIRMAR` (no se inventa seguimiento).
- **Dato culinario (`DOCUMENTED`):** la página nombra el cultivo real (por ejemplo `crop_tomate` o `crop_choclo`) y la receta real que lo aprovechó.

## 4. Dos encargos cruzados (propuesta, sin reutilizar quests existentes)

Reglas comunes: IDs nuevos `vc_cross_*`; nunca se reutilizan `quest_<comerciante>_01..03` ni `vdc_story_###`; comerciantes reales verificados en `Resources/Vendors`; objetivos con productos del catálogo real; transacción idempotente, sin NPC duplicado (VC-E12). Recompensa marcada `[BALANCE_PENDIENTE]`.

### 4.1. `vc_cross_01_once_huerta` — Elena + Tomás: la once de la cuadra

- **Comerciantes implicados:** Elena (`vendor_elena`, "Semillas & Huerto de Elena") y Tomás (`vendor_tomas`, "Panadería & Molino de Tomás"), ambos verificados.
- **Premisa (authored):** Elena junta lo del huerto y Tomás pone el pan; quieren armar una once para el local y probar si la cuadra responde.
- **Condición de disparo:** haber comprado al menos una vez en ambos comerciantes y tener al menos una receta de once ordenable (ejemplo real: `rec_pan_amasado`, nivel 1). Se presenta como mensaje `vc_msg_02` y como oferta de misión opcional; nunca interrumpe el turno (VC-E12, MX-07, `VDC-ATR-012`).
- **Objetivo:** elaborar y entregar/servir productos reales de once (por ejemplo una tanda de `rec_pan_amasado` y un plato de once real del menú), sin inventar insumos ni comprar automáticamente.
- **Recompensa:** `[BALANCE_PENDIENTE]` (recuerdo narrativo y página asociada; moneda/XP solo con aprobación de dirección; nunca doble).
- **Notas de engine:** requiere alta de un `QuestSO` nuevo con ID `vc_cross_01_once_huerta` en `QuestManager`; detalle exacto del alta `PENDIENTE_CONFIRMAR` (no se toca `Resources` en esta propuesta).

### 4.2. `vc_cross_02_frio_carne` — Bruno + Lucas: cuidar los cortes

- **Comerciantes implicados:** Bruno (`vendor_bruno`, "Carnicería Criolla de Bruno") y Lucas (`vendor_lucas`, "Carpintería y Muebles Lucas"), ambos verificados.
- **Premisa (authored):** Bruno quiere cuidar mejor los cortes y Lucas puede afinar el mesón; el restaurante aporta con servicio real, no con magia.
- **Condición de disparo:** haber comprado al menos una vez en ambos comerciantes y tener al menos una receta de parrilla ordenable (ejemplos reales: `rec_anticuchos`, `rec_barros_luco`, `rec_barros_jarpa`).
- **Objetivo:** servir una cantidad N de platos reales de parrilla (N `[BALANCE_PENDIENTE]`) y cerrar el trámite con ambos comerciantes. No aparecen ítems fuera del catálogo: no existe `ing_madera` verificado en `Resources/Ingredients` y este paquete no lo inventa.
- **Recompensa:** `[BALANCE_PENDIENTE]`; si se desea mueble concreto, dirección elige un `FurnitureSO` real existente. Prohibido moneda/XP adicionales sin aprobación (regla 6 del paquete de 40 historias).
- **Notas de engine:** misma alta de `QuestSO` nuevo (`vc_cross_02_frio_carne`, `PENDIENTE_CONFIRMAR` en `QuestManager`); pago/efecto una sola vez.

## 5. Doce reseñas del barrio (tablón de reseñas)

Reglas comunes: máximo 3 reseñas por turno, derivadas de tickets finales reales (servidos, abandonados, tiempos) y cerradas con el resumen de turno; autores ficticios; 1–2 líneas cada una; **no** modifican economía, reputación ni maestría, y no se duplican al reabrir (VC-E18, MX-10, `VDC-EXP-002-OC/NV`, HU-017). Con cero pedidos el resumen es válido y no divide por cero (QA-E17). Categoría de cada pieza: `FICTION`.

1. `vc_review_01` — *Un pasante del pasaje (ficticio)*: «La cocina estaba abierta y se veía tranquila; pasé de largo nomás.» — **Condición:** turno con 0 pedidos. **requirementID:** `VC-E18`.
2. `vc_review_02` — *Vecina del barrio (ficticia)*: «Poco movimiento, pero salí con la guata llena. Bien rico el almuerzo.» — **Condición:** turno con 1–3 pedidos servidos y 0 abandonos. **requirementID:** `VC-E18`.
3. `vc_review_03` — *Trabajador de la esquina (ficticio)*: «Full el local al mediodía y igual me atendieron al tiro.» — **Condición:** turno con 4 o más pedidos servidos y 0 abandonos. **requirementID:** `VC-E18`.
4. `vc_review_04` — *Cliente de paso (ficticio)*: «La comida llegó bien, aunque alguien se cansó de esperar. Ojo con las horas peak.» — **Condición:** turno con al menos 1 abandono y 1 servido. **requirementID:** `VC-E18`.
5. `vc_review_05` — *Alguien con paciencia corta (ficticio)*: «No me alcanzó la espera. Voy a volver con más tiempo.» — **Condición:** turno con al menos 1 abandono y 0 servidos. **requirementID:** `VC-E18`.
6. `vc_review_06` — *Cliente con hambre y apuro (ficticio)*: «Pedí, pagué y me fui rápido: la espera fue corta de verdad.» — **Condición:** tiempo promedio de atención bajo el umbral que defina balance (`PENDIENTE_CONFIRMAR`). **requirementID:** `VC-E18`.
7. `vc_review_07` — *Comensal paciente (ficticio)*: «La espera se sintió larga, pero el plato valía la pena.» — **Condición:** tiempo promedio de atención sobre el umbral que defina balance (`PENDIENTE_CONFIRMAR`). **requirementID:** `VC-E18`.
8. `vc_review_08` — *Turista ficticio*: «Dicen que el italiano de la casa es cosa seria. Confirmo.» — **Condición:** primer servicio pagado de `rec_completo_italiano`. **requirementID:** `VC-E18`, `HU-018`.
9. `vc_review_09` — *Vecino de cuchara larga (ficticio)*: «Se nota que el guiso lleva su tiempo: quedó con sabor a casa.» — **Condición:** primer servicio pagado de `rec_charquican`. **requirementID:** `VC-E18`, `HU-018`.
10. `vc_review_10` — *Mesa familiar (ficticia)*: «Éramos varios y cada uno pidió lo suyo; no se les confundió ni un plato.» — **Condición:** mesa de grupo (2–4 comensales, `CustomerPartyController`) atendida completa, sin subpedidos huérfanos. **requirementID:** `HU-012`, `VC-E18`.
11. `vc_review_11` — *Once de la tarde (ficticio)*: «Llegué a la once y encontré el lugar justo para conversar.» — **Condición:** turno abierto en la franja de once (`OnMealIntervalChanged`) con al menos 1 servicio pagado. **requirementID:** `VC-E18`, `HU-018`.
12. `vc_review_12` — *Dos mesas al mismo tiempo (ficticio)*: «Dos mesas pidieron lo mismo y ambas quedaron contentas; orden impecable.» — **Condición:** dos tickets independientes con la misma receta servidos en el mismo turno. **requirementID:** `VC-E18`.

## 6. Seis mensajes de teléfono (cola local, offline)

Reglas comunes: cola local `deliveryMessages` (propuesta, `PENDIENTE_CONFIRMAR`; requiere ADR) sin simular mensajería real, sin usuarios reales, sin notificaciones persistentes duplicadas y sin bloquear el control (VC-E20, `VDC-PHONE-002`). Cada mensaje es idempotente: se entrega una sola vez por partida. Categoría de cada pieza: `FICTION` (texto authored sobre comerciantes reales).

1. `vc_msg_01` — *Elena*: «Hola, chef. Ya tengo la primera carga del huerto lista. / Pase cuando quiera y armamos el pedido. / Un gusto tenerlos en la cuadra. — Elena» — **Condición:** primera compra registrada en `vendor_elena`. **requirementID:** `VC-E20`.
2. `vc_msg_02` — *Tomás*: «Buenas, chef. La harina está fresca. / Si se animan a armar una once con Elena, yo pongo el pan. / Avísenme y le damos con la prueba. — Tomás» — **Condición:** `vc_cross_01_once_huerta` disponible (compras verificadas en Elena y Tomás). **requirementID:** `VC-E20`, `VC-E12`.
3. `vc_msg_03` — *Bruno*: «Chef, ese Barros Luco suyo quedó de lujo. / Cuando quiera le muestro un corte nuevo. / Pase cuando ande por la feria. — Bruno» — **Condición:** primer `rec_barros_luco` servido y pagado. **requirementID:** `VC-E20`.
4. `vc_msg_04` — *Lucas*: «Hola. Vi que el salón va creciendo. / Si necesita un mueble medido o afirmar una pata, me avisa. / Le dejo presupuesto sin compromiso. — Lucas» — **Condición:** primera compra registrada en `vendor_lucas`. **requirementID:** `VC-E20`.
5. `vc_msg_05` — *Sofía*: «Chef, el barrio está hablando lindo del local. / Hay reseñas nuevas en el teléfono cuando cierre el turno. / Ojo con las esperas de la hora peak. — Sofía» — **Condición:** primera reseña del tablón generada (VC-E18 activo; no se repite al reabrir el teléfono). **requirementID:** `VC-E20`, `VC-E18`.
6. `vc_msg_06` — *Marina*: «Chef, llegó pescado fresco de la lonja. / Si quiere probar una receta con pescado, lo tengo reservado. / Consulte por el salmón cuando pueda. — Marina» — **Condición:** primer plato con pescado servido y pagado (p. ej. `rec_salmon_grill` o `rec_chupe_de_jaiba`, si están desbloqueados en la partida). **requirementID:** `VC-E20`.

## 7. Ocho titulares de radio (boletín ficticio offline)

Reglas comunes: textos `FICTION` de 1–2 líneas con respaldo `DOCUMENTED` de un flag/flujo real; se muestran como boletín dentro de la app Música/Radio Local (`PhoneUIController`; `CustomRadioManager` ya reproduce música local del jugador); nunca se finge una emisora real de Vicuña, no hay streaming ni red, y no interrumpen controles (VC-E21, MX-12, `VDC-EXP-005-OC/NV`). Anti-repeat y máxima una aparición por flag.

1. `vc_radio_01` — «La cocina de la cuadra abrió sus puertas. El primer turno quedó registrado en el libro.» — **Categoría:** `FICTION` (respaldo: primer cierre con ≥1 servido, `RestaurantOperatingManager`). **Condición:** primer turno cerrado con al menos 1 pedido servido. **requirementID:** `VC-E21`.
2. `vc_radio_02` — «Plato a la mesa: el restaurante sirvió su primera receta de la carta. Ojo a la cocina del sector.» — **Categoría:** `FICTION` (respaldo: primer `OnCustomerServed`). **Condición:** primer pedido servido y pagado. **requirementID:** `VC-E21`.
3. `vc_radio_03` — «Primera estrella de la casa: una receta llegó a su primer nivel de maestría.» — **Categoría:** `FICTION` (respaldo: primera estrella, umbrales reales 3/8/15/25/40 servicios pagados). **Condición:** primer `OnRecipeMasteryUpgraded` a 1 estrella. **requirementID:** `VC-E21`.
4. `vc_radio_04` — «Un comerciante de la cuadra y el restaurante cerraron un trato redondo.» — **Categoría:** `FICTION` (respaldo: primer `OnQuestCompleted` de un arco `quest_<comerciante>_01..03`). **Condición:** primer arco de comerciante completado. **requirementID:** `VC-E21`.
5. `vc_radio_05` — «La huerta dio su primera cosecha. La tierra también firma la carta.» — **Categoría:** `FICTION` (respaldo: primer `OnCropHarvested`). **Condición:** primera cosecha de un cultivo `crop_*`. **requirementID:** `VC-E21`.
6. `vc_radio_06` — «Es la hora de la once en el restaurante. La tarde se sirve despacio.» — **Categoría:** `FICTION` (respaldo: franja de once de `WorldClockManager` / `OnMealIntervalChanged`). **Condición:** primera vez que el local está abierto al entrar a la franja de once. **requirementID:** `VC-E21`.
7. `vc_radio_07` — «El salón estrenó un rincón nuevo. El local crece de a poquito y con estilo.» — **Categoría:** `FICTION` (respaldo: primera colocación en modo construcción, `BuildManager`/`ExpansionManager`). **Condición:** primer mueble o decoración colocados. **requirementID:** `VC-E21`.
8. `vc_radio_08` — «Un comensal se fue sin alcanzar su plato. Mañana será otra jornada.» — **Categoría:** `FICTION` (respaldo: `OnCustomerLeft` por paciencia agotada). **Condición:** turno con al menos 1 abandono; tono neutro, sin castigo adicional. **requirementID:** `VC-E21`.

## 8. Tabla de cobertura

| Pieza | requirementID | Condición | Categoría |
|---|---|---|---|
| `vc_ficticio_norma_vecina` | `VC-E04`, `MX-01` | pool normal de clientes; no Player/Helper | `FICTION` |
| `vc_ficticio_rodrigo_trabajador` | `VC-E04`, `HU-009` | pool normal; probabilidad en franja almuerzo | `FICTION` |
| `vc_ficticio_josefa_estudiante` | `VC-E04`, `HU-018` | pool normal; probabilidad en franja once | `FICTION` |
| `vc_moment_01_llegada` | `VC-E06`, `HU-016` | cliente registrado sin pedido aún | `FICTION` |
| `vc_moment_02_pedido` | `HU-002`, `VC-E06` | `OnCustomerOrdered` con `orderedDish` vigente | `FICTION` |
| `vc_moment_03_espera_tranquila` | `HU-010`, `VC-E06` | cruce de 60% de `currentPatience` | `FICTION` |
| `vc_moment_04_espera_urgente` | `HU-010`, `HU-006` | cruces de 30% y 10% | `FICTION` |
| `vc_moment_05_servido` | `HU-011`, `VC-E05` | plato correcto entregado, cobro único | `FICTION` |
| `vc_moment_06_abandono` | `HU-011`, `VC-E06` | paciencia 0; penalización única | `FICTION` |
| `vc_nota_01` | `VC-E13`, `VC-E14`, `MX-06` | primera compra pagada a un comerciante real | `FICTION` + dato `DOCUMENTED` |
| `vc_nota_02` | `VC-E13`, `VC-E14`, `MX-06` | primera receta servida y pagada | `FICTION` + dato `DOCUMENTED` |
| `vc_nota_03` | `VC-E13`, `VC-E14`, `MX-06` | primer arco `quest_<comerciante>_01..03` completado | `FICTION` + dato `DOCUMENTED` |
| `vc_nota_04` | `VC-E13`, `VC-E14`, `MX-06` | cierre de turno con ≥1 servido y 0 abandonos | `FICTION` + dato `DOCUMENTED` |
| `vc_nota_05` | `VC-E13`, `VC-E14`, `MX-06` | primera cosecha usada en plato servido y pagado | `FICTION` + dato `DOCUMENTED` |
| `vc_cross_01_once_huerta` | `VC-E12`, `MX-07` | compras previas Elena y Tomás + receta de once | `FICTION` (recompensa `[BALANCE_PENDIENTE]`) |
| `vc_cross_02_frio_carne` | `VC-E12`, `MX-07` | compras previas Bruno y Lucas + receta de parrilla | `FICTION` (recompensa `[BALANCE_PENDIENTE]`) |
| `vc_review_01` | `VC-E18`, `MX-10` | turno con 0 pedidos | `FICTION` |
| `vc_review_02` | `VC-E18`, `MX-10` | 1–3 servidos, 0 abandonos | `FICTION` |
| `vc_review_03` | `VC-E18`, `MX-10` | 4 o más servidos, 0 abandonos | `FICTION` |
| `vc_review_04` | `VC-E18`, `MX-10` | ≥1 abandono y ≥1 servido | `FICTION` |
| `vc_review_05` | `VC-E18`, `MX-10` | ≥1 abandono y 0 servidos | `FICTION` |
| `vc_review_06` | `VC-E18`, `MX-10` | tiempo promedio bajo umbral (`PENDIENTE_CONFIRMAR`) | `FICTION` |
| `vc_review_07` | `VC-E18`, `MX-10` | tiempo promedio sobre umbral (`PENDIENTE_CONFIRMAR`) | `FICTION` |
| `vc_review_08` | `VC-E18`, `HU-018` | primer servicio pagado de `rec_completo_italiano` | `FICTION` |
| `vc_review_09` | `VC-E18`, `HU-018` | primer servicio pagado de `rec_charquican` | `FICTION` |
| `vc_review_10` | `HU-012`, `VC-E18` | mesa grupal 2–4 atendida completa | `FICTION` |
| `vc_review_11` | `VC-E18`, `HU-018` | franja once con ≥1 servicio pagado | `FICTION` |
| `vc_review_12` | `VC-E18` | dos tickets con la misma receta servidos | `FICTION` |
| `vc_msg_01` | `VC-E20` | primera compra en `vendor_elena` | `FICTION` |
| `vc_msg_02` | `VC-E20`, `VC-E12` | encargo `vc_cross_01` disponible | `FICTION` |
| `vc_msg_03` | `VC-E20` | primer `rec_barros_luco` servido y pagado | `FICTION` |
| `vc_msg_04` | `VC-E20` | primera compra en `vendor_lucas` | `FICTION` |
| `vc_msg_05` | `VC-E20`, `VC-E18` | primera reseña generada | `FICTION` |
| `vc_msg_06` | `VC-E20` | primer plato de pescado servido y pagado | `FICTION` |
| `vc_radio_01` | `VC-E21`, `MX-12` | primer cierre con ≥1 servido | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_02` | `VC-E21`, `MX-12` | primer `OnCustomerServed` | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_03` | `VC-E21`, `MX-12` | primera estrella de maestría | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_04` | `VC-E21`, `MX-12` | primer arco completado | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_05` | `VC-E21`, `MX-12` | primer `OnCropHarvested` | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_06` | `VC-E21`, `MX-12` | entrada a franja de once con local abierto | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_07` | `VC-E21`, `MX-12` | primera colocación en modo construcción | `FICTION` / flag `DOCUMENTED` |
| `vc_radio_08` | `VC-E21`, `MX-12` | turno con ≥1 abandono | `FICTION` / flag `DOCUMENTED` |

## 9. Cumplimiento de criterios de aceptación

- **es-CL natural:** todas las líneas usan registros chilenos cotidianos y cercanos ("al tiro", "me tinca", "pucha", "andar con el tiempo justo"), sin traducir literalmente.
- **Variables reales o marcadas:** se usan solo variables y flujos citados en las fuentes (`currentPatience`, `OnCustomerOrdered/Served/Left`, `vendor_*`, `rec_*`, `crop_*`, `cust_normal`/`cust_impatient`); todo lo no verificable queda marcado `PENDIENTE_CONFIRMAR` en §10. No se inventan IDs `quest_...` ni nombres de Friends.
- **Categorías `FICTION`/`DOCUMENTED`:** cada pieza declara su categoría en su sección y en la tabla de cobertura; ante duda se usa `FICTION`.
- **Sin biografías de Friends:** los tres clientes son personajes de ficción con ID `vc_ficticio_*`; no se usa el elenco Friends ni `worker_helper`/`npc_tomas`, y no se les atribuyen historias personales.
- **Sin hechos patrimoniales inventados:** no se afirman emisoras, comercios ni sucesos reales de Vicuña/Elqui; la radio es un boletín ficticio del juego y nada se atribuye a personas reales.
- **Cada línea enlaza requirementID y condición:** las 42 piezas declaran `requirementID` (HU / VC-E / MX) y su condición de disparo en la sección correspondiente y en la tabla de cobertura.

## 10. PENDIENTE_CONFIRMAR, riesgos y compatibilidad con el paquete de 40 historias

**PENDIENTE_CONFIRMAR (no inventar hasta verificar en Unity/código):**

1. Firma y uso exactos de `RecipeManager.IsRecipeOrderable` (citada por el paquete de 40 historias; no verificada aquí en código).
2. Nombres de servicios/SO propuestos que aún no existen (`CustomerDialogueSO`, `CustomerMomentSO`, `CustomerMemoryService`, `VillageNotebookService`, `VillageMessageService`, `ShiftSummaryService`; auditoría registrada en `AI_SESSION_LOG.md`, `VDC-DIR-20261019-07`).
3. Campos de save propuestos (`regularCustomers`, `unlockedNotebookPages`, `completedVillageMoments`, `deliveryMessages`): requieren ADR, contrato de IDs y test de migración antes de escribirse.
4. Umbral numérico de "tiempo promedio" que separa `vc_review_06` de `vc_review_07`.
5. Cantidad N de platos de parrilla del encargo `vc_cross_02_frio_carne` y tipo de recompensa de ambos encargos (`[BALANCE_PENDIENTE]`).
6. Instrumentación del cruce "cosecha → plato servido y pagado" de `vc_nota_05`.
7. Alta exacta de los nuevos `QuestSO` (`vc_cross_01`, `vc_cross_02`) dentro de `QuestManager` y su política de recompensa única.
8. Punto de integración del boletín de radio en la app Música/Radio Local y del tablón de reseñas/mensajes en `PhoneUIController`.
9. Variable `{playerName}`: §4.1 la admite "cuando es válido"; obtener/dejar fuera según confirmación de datos reales del jugador.

**Conflictos y rozamientos registrados con el paquete de 40 historias (no se modifica ese paquete):**

- **Cuaderno:** `vdc_story_007` declara incorporar "el primer fragmento del cuaderno sin portada" y `vdc_story_029`/`vdc_story_040` agregan páginas posteriores. Este paquete propone cinco páginas iniciales con claves `vc_nota_01..05`; si ambos se implementan, dirección debe decidir numeración editorial y compartir una única estructura de `unlockedNotebookPages` para no duplicar recompensas de texto.
- **Perfil recurrente duplicado:** la clienta de `vdc_story_004` (estudiante ficticia) se solapa con `vc_ficticio_josefa_estudiante`. Propuesta: tratarlas como la misma identidad de ficción si dirección lo aprueba; si no, mantenerlas separadas sin memoria compartida.
- **Recompensas:** el paquete de 40 historias define recompensas solo textuales; este paquete sigue la misma regla y marca `[BALANCE_PENDIENTE]` cualquier excepción. Si dirección aprueba moneda/XP, ambos documentos deben actualizarse juntos.
- **Prefijos de ID:** `vdc_story_###` (paquete de 40) y `vc_*` (este paquete) no colisionan, pero son visualmente parecidos; se sugiere que la futura revisión de dirección unifique la convención sin renombrar lo ya publicado.
- **Nada más detectado:** el resto de las 40 historias (actos, recetas, tono Vicuña ficticia, cuaderno sin portada, Friends como personajes visuales sin biografía) es compatible con este paquete.

**Anexo A — variables y flags citados (realidad declarada):**

| Referencia | Estado | Fuente |
|---|---|---|
| `CustomerController.currentPatience` / `maxPatience` | real | análisis de pedidos §1/§4 |
| `Table.pendingDinerOrders`, `orderedDish` | real | análisis de pedidos §1; HU-002 |
| `OnCustomerOrdered` / `OnCustomerServed` / `OnCustomerLeft` | real | análisis de pedidos §1 |
| `OnDishDelivered`, `OnRecipeMasteryUpgraded`, `OnMealIntervalChanged` | citados como reales | expansión §5.2 |
| `OnQuestCompleted`, `OnCropHarvested` | real | AGENTS.md §4.1; expansión §5.2 |
| `RestaurantOperatingManager`, `WorldClockManager`, `FrenzyManager`, `QuestManager`, `RecipeMasteryManager`, `ExpansionManager`, `BuildManager`, `PhoneUIController` | reales (existen en `Scripts`) | repositorio |
| `CustomRadioManager` | real (reproduce música local; el boletín de titulares es UI nueva propuesta) | `GUIA_SISTEMA_MUSICA_Y_RADIO.md` |
| `vendor_elena`, `vendor_tomas`, `vendor_bruno`, `vendor_lucas`, `vendor_sofia`, `vendor_marina` (+ arcos `quest_<comerciante>_01..03`) | reales | `Resources/Vendors`, `Resources/Quests` |
| `rec_completo_italiano`, `rec_barros_luco`, `rec_charquican`, `rec_pan_amasado`, `rec_mote_huesillos`, `rec_salmon_grill`, `rec_chupe_de_jaiba` | reales | `Resources/Recipes` |
| `crop_tomate`, `crop_choclo` (cultivos `crop_*`) | reales | `Resources/Crops` |
| `cust_normal`, `cust_impatient` | reales | `Resources/Customers` |
| `CustomerDialogueSO`, `CustomerMomentSO`, `fictionalCustomerID`, `regularCustomers`, `unlockedNotebookPages`, `deliveryMessages`, `ShiftSummaryService` | propuestos, no verificados | `PENDIENTE_CONFIRMAR` |
| `GetInstanceID` como clave persistente | prohibido | análisis de pedidos §5.2 |

**Cierre.** Este documento es una propuesta de contenido narrativo. No está implementado ni probado en Unity; su integración corresponde a las tarjetas `VDC-ATR-011/012/013`, `VDC-PHONE-002`, `VDC-EXP-002/005` y a la revisión de dirección y del propietario. Sin commit ni push.
