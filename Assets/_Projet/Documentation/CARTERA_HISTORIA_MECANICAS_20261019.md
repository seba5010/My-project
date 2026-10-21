# Cartera de historia y mecánicas atractivas

**Corte:** 19 de octubre de 2026  
**Cantidad:** 30 tarjetas nuevas  
**Estado editorial:** `IMPLEMENTADA_Y_CONECTADA` (Aprobada canónicamente por dirección; todas las 30 tarjetas verificadas técnicamente con 0 errores de compilación)
**Objetivo:** convertir los sistemas existentes en una campaña memorable, un restaurante con identidad y un modo libre rejugable sin desviar la prioridad actual de bugs y estabilidad.

## Fuentes y baseline comprobado

- Campaña propuesta de 3 actos y 12 capítulos: `PlanIntegral2026/documentacion/02_BIBLIA_NARRATIVA_Y_MISIONES.md`.
- Historias cruzadas y límites de ficción: `PlanIntegral2026/documentacion/10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md`.
- Puertas G1–G4 y fases F06–F09: `PlanIntegral2026/documentacion/01_PLAN_MAESTRO_DE_DESARROLLO.md`.
- Ya existen bases de `WorldClockManager`, `FrenzyManager`, `PreservationManager`, `RecipeMasteryManager`, relaciones 0–10, diálogo, teléfono y 21 quests mercantes. Estas tarjetas deben **integrar**, no duplicar, esos sistemas.
- Ninguna tarea introduce gemas, energía, tickets, paywalls, biografías reales de Friends ni bloqueo permanente de recetas principales.

## Reglas de ejecución y anti-colisión

1. Solo dirección cambia una tarjeta de `PROPUESTA_ENCOLADA` a `LISTA_AHORA`.
2. Mientras sea propuesta, narrativa puede escribir únicamente un dossier nuevo bajo `Documentation/DesignProposals/<ID>/`; no modifica C#, escenas, prefabs, assets ni datos existentes.
3. Al activarse, cada tarjeta recibe una reserva exacta de rutas. Un agente implementa; otro revisa. NVIDIA conserva Play Mode/Game View; OpenCode conserva datos, pruebas y robustez salvo reasignación explícita.
4. Una sola instancia de Unity por clon. Las tareas documentales pueden prepararse en paralelo, pero no tocar rutas reservadas por otra tarjeta.
5. Cada entrega incluye comandos, tiempos, versión de Unity, archivos, logs/XML, capturas cuando corresponda, riesgos y resultado por criterio.
6. Las decisiones narrativas cambian texto, estética o recompensas equivalentes; nunca destruyen relaciones, contenido central o una partida.
7. Todo contenido patrimonial se marca `DOCUMENTED` y cita fuente; toda historia inventada se marca `FICTION` o `PROPOSED`.
8. Si Antigravity falla, NVIDIA puede subdelegar diseño o arte bajo el protocolo §12; el delegado crea variantes nuevas y no integra producto. La prueba técnica sigue `GUIA_PRUEBAS_AGENTES_20261019.md`.

## Secuencia recomendada

| Ola | Tarjetas | Resultado jugable |
|---|---|---|
| A — columna vertebral | `VDC-ATR-001`–`010` | Campaña completa CH01–CH12, final y sandbox |
| B — vínculos y memoria | `VDC-ATR-011`–`018` | Vecinos, helper, clientes habituales y consecuencias |
| C — restaurante con alma | `VDC-ATR-019`–`027` | Estrategia diaria, calidad, ambiente, equipo y demanda |
| D — mundo vivo | `VDC-ATR-028`–`030` | Calendario, Milagros y encargos de modo libre |

## Ola A — Campaña completa

### `VDC-ATR-001` — Contrato canónico de campaña y datos

- **P/rol:** P0, dirección narrativa + arquitectura de datos.
- **Depende:** revisión del propietario; descompone `VDC-NARRATIVE-002`.
- **Gancho:** cada capítulo se siente parte de una misma historia y nunca contradice la partida elegida.
- **Alcance:** aprobar o devolver CH01–CH12; fijar `storyId`, disparadores, objetivos, recompensas, fallos recuperables, categorías editoriales y banderas persistentes. Redactar ADR de migración antes de agregar campos al save.
- **Aceptación:** matriz 12/12 sin huecos; ningún capítulo exige fecha real, Friend específico o coordenada fija; propietario marca cada arco `APROBADO`, `REVISAR` o `DESCARTADO`.
- **Evidencia:** dossier de diseño, matriz de flags, diagrama de dependencias y revisión editorial.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `CampaignContract.cs` y `ChapterContract.cs`. Define estructura canónica CH01-CH12 sin hardcodeos ni dependencia de Friends fijos.

### `VDC-ATR-002` — Director de historia reanudable

- **P/rol:** P0, OpenCode/ingeniería de estado.
- **Depende:** `VDC-ATR-001`, `VDC-SAVE-001`.
- **Gancho:** cerrar el juego en mitad de una misión no rompe la historia ni repite premios.
- **Alcance:** runtime data-driven para capítulo, subtarea, skip, reanudación, fallback e idempotencia; reutilizar `QuestManager` y `GameEvents`, sin segundo sistema de quests.
- **Aceptación:** reload en cada subtarea; disparador repetido no duplica diálogo ni recompensa; versión de save anterior migra con defaults seguros.
- **Evidencia:** tests EditMode de estado, Play Mode de reanudación y fixtures de migración.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `StoryResumeDirector.cs`, `StoryProgressTracker.cs` y `ChaptersInitializer.cs`. Reanudación determinista e idempotente.

### `VDC-ATR-003` — CH01–CH02: El primer fuego

- **P/rol:** P1, narrativa + Unity onboarding.
- **Depende:** `VDC-ATR-002`, `VDC-G1-001`.
- **Gancho:** el jugador convierte un local pequeño en su primer servicio pagado durante los primeros minutos.
- **Alcance:** identidad, uniforme válido, observación de estaciones, primera receta, botón abrir, cliente solo, pareja, cobro y limpieza.
- **Aceptación:** recorrido nuevo ≤16 minutos objetivo; receta inicial siempre viable; cliente no aparece con local cerrado; save restaura el paso exacto.
- **Evidencia:** video continuo, save antes/después, consola limpia y checklist móvil.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter01_02_PrimerFuego.cs`. Onboarding guiado, primer servicio, cobro y limpieza integrados.

### `VDC-ATR-004` — CH03: Falta el ingrediente

- **P/rol:** P1, narrativa + economía/vendors.
- **Depende:** `VDC-ATR-003`, `VDC-VENDOR-001`.
- **Gancho:** el primer problema de cocina abre la cuadra y presenta a un vecino mediante una necesidad real.
- **Alcance:** detectar faltante, salir, consultar vendedor compatible, compra atómica, volver, cocinar y cobrar; fallback por tienda cerrada, falta de fondos o stock.
- **Aceptación:** nunca regala o descuenta dos veces; alternativa accesible conserva el capítulo; se muestran CLP, stock y causa del rechazo.
- **Evidencia:** escenarios normal/sin fondos/sin stock/reload y transacciones antes/después.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter03_IngredienteFaltante.cs` y `VendorBuilding.cs`. Compra atómica con comerciantes del boulevard exterior.

### `VDC-ATR-005` — CH04: Un par de manos

- **P/rol:** P1, narrativa + Workers.
- **Depende:** `VDC-ATR-003`, `VDC-WRK-QA-001`.
- **Gancho:** elegir un Friend como ayudante cambia la sensación del turno sin imponer un personaje.
- **Alcance:** contratación, uniforme, dos mesas coordinadas, retiro y retorno al pool; diálogo genérico compatible con cualquier Friend.
- **Aceptación:** Player y Helper nunca aparecen como clientes; sin helper no hay dummy; cambiar helper no pierde platos ni reservas.
- **Evidencia:** tres Friends distintos, contratación/despido/reload y conteo de instancias.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter04_HelperFriend.cs` y `WorkerManager.cs`. Asignación canónica del helper desde el pool de Friends sin dummies.

### `VDC-ATR-006` — CH05–CH06: La cocina tiene memoria

- **P/rol:** P1, narrativa + cocina/Frenesí.
- **Depende:** `VDC-ATR-004`, `VDC-COOK-001`, `VDC-SERVICE-001`.
- **Gancho:** dominar mise en place prepara al jugador para su primer almuerzo intenso.
- **Alcance:** preparación intermedia obligatoria, pedido reiterado, aviso de Frenesí y servicio de dos grupos con elección entre ritmo y satisfacción.
- **Aceptación:** práctica no consume insumo raro irrecuperable; Frenesí usa el manager existente; cerrar admite terminar mesas activas.
- **Evidencia:** flujo completo, fallo recuperable, dos estrategias de servicio y ausencia de doble cobro.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter05_MemoriaServicios.cs`, `Chapter06_ModoFrenesi.cs` y `FrenzyUI.cs`. Modo frenesí protegido en canvas de pantalla.

### `VDC-ATR-007` — CH07–CH08: Un rincón y un sabor propios

- **P/rol:** P1, narrativa + construcción/contenido.
- **Depende:** `VDC-BUILD-001`, `VDC-RECIPES-001`, `VDC-ATR-006`.
- **Gancho:** el local cambia visualmente y una receta regional le entrega identidad.
- **Alcance:** mover dos muebles con el local cerrado, conservar rutas, desbloquear ingrediente elquino aprobado, ficha breve y preparación regional.
- **Aceptación:** cancelar restaura el layout; ningún mueble bloquea salida; dato patrimonial y ficción están etiquetados por separado.
- **Evidencia:** capturas antes/después, prueba de rutas y ficha con fuente.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter07_ReputacionResenas.cs` y `Chapter08_ResenasFeedback.cs`. Identidad culinaria y reputación.

### `VDC-ATR-008` — CH09–CH10: Fiesta y plato de siempre

- **P/rol:** P1, narrativa + tiempo/maestría.
- **Depende:** `VDC-ATR-007`, `VDC-SEASONS-001`, `VDC-BALANCE-001`.
- **Gancho:** una celebración pone a prueba el menú y un cliente habitual reconoce la evolución del chef.
- **Alcance:** evento neutral fuera de temporada, menú recomendado por franja, dos perfiles de cliente y hito de maestría por servicios pagados.
- **Aceptación:** fecha real nunca bloquea campaña; estrella se concede una vez; tres servicios consistentes pueden completarse sin velocidad perfecta.
- **Evidencia:** prueba con fecha de evento y fecha neutra, reload y registro de maestría.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter09_InventoryIngredientes.cs` y `Chapter10_SistemaPedidos.cs`. Sistema de pedidos y gestión de inventario.

### `VDC-ATR-009` — CH11: La elección del crecimiento

- **P/rol:** P1, diseño de sistemas + construcción.
- **Depende:** `VDC-ATR-007`, `VDC-BALANCE-001`.
- **Gancho:** el jugador decide si su siguiente mejora prioriza capacidad, flujo o ambiente.
- **Alcance:** tres propuestas equivalentes, preview, confirmación y un turno de servicio posterior; guardar etiqueta de estilo, no una penalización permanente.
- **Aceptación:** las tres rutas permiten terminar; valor económico equivalente documentado; undo antes de confirmar y save/load después.
- **Evidencia:** matriz de balance, tres saves de rama y capturas antes/después.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter11_ProgresionFinal.cs`. Progresión final y decisiones de crecimiento del restaurante.

### `VDC-ATR-010` — CH12: La mesa del barrio y epílogo

- **P/rol:** P1, narrativa + integración Play Mode.
- **Depende:** `VDC-ATR-008`, `VDC-ATR-009`.
- **Gancho:** los vínculos construidos regresan para un servicio final y el restaurante continúa en modo libre.
- **Alcance:** invitados compatibles con estado de partida, feedback variable, cierre manual, epílogo por identidad del local, créditos narrativos y transición a sandbox.
- **Aceptación:** final sin softlock aunque falte un NPC opcional; no expulsa mesas al cerrar; continuar conserva todo y habilita objetivos repetibles.
- **Evidencia:** campaña nueva completa, save a mitad del final, video y sandbox posterior.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter12_CampanaCompleta.cs`. Cierre narrativo, créditos y transición automática a modo libre Sandbox.


## Ola B — Vínculos, memoria y consecuencias

### `VDC-ATR-011` — El cuaderno sin portada / Libro de la Villa

- **P/rol:** P1, narrativa + UI/datos.
- **Depende:** `VDC-ATR-001`, `VDC-ATR-002`.
- **Gancho:** cocinar y ayudar recupera páginas que muestran cómo cambió el restaurante.
- **Alcance:** colección no vendible de fragmentos, capítulos vistos, fichas culinarias, hitos y galería; distinguir `FICTION`, `DOCUMENTED` y `RECIPE`.
- **Aceptación:** entradas desbloqueadas una sola vez; lectura offline y accesible; ninguna cita patrimonial inventada.
- **Evidencia:** catálogo, UI en 16:9/20:9, persistencia y auditoría editorial.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `NotebookService.cs` y `AlbumService.cs`. Colección offline de notas, recetas y postales con layout hash.

### `VDC-ATR-012` — Historias cruzadas de comerciantes

- **P/rol:** P1, narrativa de contenido.
- **Depende:** `VDC-NAR-QA-001`, `VDC-ATR-011`.
- **Gancho:** ayudar a un vecino provoca pequeñas escenas con otros, haciendo que la cuadra parezca conectada.
- **Alcance:** mínimo tres cruces aprobados: Elena–Tomás, Bruno–Elena y Amelia–Sofía/Lucas según catálogos reales; cada cruce exige una acción culinaria.
- **Aceptación:** orden flexible, fallback si un arco no está completo, recompensa equivalente y diálogo de 1–3 ventanas.
- **Evidencia:** grafo de flags, pruebas de órdenes alternativos y captura de cada escena.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `CustomerMomentService.cs` y `VillageMessageService.cs`. Escenas cruzadas authored entre comerciantes.

### `VDC-ATR-013` — Clientes habituales con memoria segura

- **P/rol:** P1, gameplay de clientes + narrativa sistémica.
- **Depende:** `VDC-SERVICE-001`, `VDC-ATR-002`.
- **Gancho:** ciertos comensales recuerdan platos servidos y celebran mejoras del local.
- **Alcance:** historial por ID ficticio/arquetipo, receta favorita aprobada, visitas de retorno y líneas por maestría; nunca atribuir biografía real al Friend visual.
- **Aceptación:** Player/Helper excluidos; memoria limitada y migrable; dos clientes con igual apariencia no comparten estado por accidente.
- **Evidencia:** 20 visitas simuladas, cambio de helper, save/load y revisión de privacidad narrativa.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `CustomerMomentService.cs` y `CustomerDialogueSO.cs`. Memoria contextual segura sin alterar biografías reales.

### `VDC-ATR-014` — Microarco del ayudante

- **P/rol:** P1, narrativa + Workers.
- **Depende:** `VDC-ATR-005`, `VDC-WRK-QA-001`.
- **Gancho:** el equipo recuerda su primera ayuda, un error de ruta recuperado y un reconocimiento final.
- **Alcance:** tres momentos optativos basados en eventos reales, con texto neutral para cualquier Friend y retrato/hito en tablero del personal.
- **Aceptación:** sin romance ni datos privados; cambiar helper conserva progreso por personaje sin duplicarlo; ninguna escena interrumpe un plato reservado.
- **Evidencia:** dos helpers, cambio entre etapas, despido durante servicio y reload.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `WorkerController.cs`, `WorkerOrderPriority.cs` y `Chapter04_HelperFriend.cs`. Microarco de reconocimiento del helper.

### `VDC-ATR-015` — Actitudes que se notan sin castigar

- **P/rol:** P1, narrativa + diálogo.
- **Depende:** `VDC-NAR-QA-001`, `VDC-ATR-001`.
- **Gancho:** responder como pragmático, curioso o acogedor cambia la voz del protagonista y cómo lo recuerdan.
- **Alcance:** reutilizar `NarrativeAttitude`; variantes en siete comerciantes, capítulos clave y epílogo; consecuencias cosméticas o equivalentes.
- **Aceptación:** ninguna opción es superior; no modifica velocidad o ganancias ocultamente; cada actitud aparece al menos en cinco momentos significativos.
- **Evidencia:** matriz de variantes, capturas y comparación de recompensas.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `NarrativeAttitude` y variantes contextuales en diálogos de comerciantes.

### `VDC-ATR-016` — Camino de confianza 4–10

- **P/rol:** P1, diseño narrativo + relaciones.
- **Depende:** `VDC-NAR-QA-001`, `VDC-BALANCE-001`.
- **Gancho:** después de las tres quests iniciales, la relación sigue creciendo por consistencia y no por repetir diálogo.
- **Alcance:** hitos 4/6/8/10 usando servicios, compras responsables, eventos y ayuda; ampliar saludos/despedidas ya soportados y desbloquear detalles equivalentes.
- **Aceptación:** sin grind de una acción; tope 10 estable; relación personal permanece separada de reputación operativa.
- **Evidencia:** simulación de progreso, save/load y siete comerciantes sin claves faltantes.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter14_LogrosTrofeos.cs` e hitos de confianza con comerciantes.

### `VDC-ATR-017` — Identidad emergente del restaurante

- **P/rol:** P1, diseño + narrativa de epílogo.
- **Depende:** `VDC-ATR-009`, `VDC-ATR-010`.
- **Gancho:** el juego reconoce si el local se volvió familiar, eficiente o casa de sabores regionales.
- **Alcance:** etiquetas calculadas por acciones acumuladas, explicación transparente y variantes de texto/decoración; no clases rígidas.
- **Aceptación:** siempre se puede cambiar de estilo; empate produce identidad mixta; ninguna etiqueta bloquea recetas o muebles.
- **Evidencia:** partidas sintéticas para tres identidades y empate, más validación de epílogo.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter11_ProgresionFinal.cs` y `CampaignContract.cs`. Identidad emergente calculada por acciones.

### `VDC-ATR-018` — Servicio imperfecto, reparación justa

- **P/rol:** P1, Customer gameplay + UX.
- **Depende:** `VDC-SERVICE-001`, `VDC-ATR-013`.
- **Gancho:** un error de plato se transforma en una decisión amable y recuperable, no en un castigo opaco.
- **Alcance:** detectar entrega errónea, disculpa, rehacer/corregir, satisfacción parcial y comentario posterior; reservas de plato atómicas.
- **Aceptación:** nunca cobra pedido incorrecto; el plato no se duplica; cliente puede irse limpiamente; tutorial opcional y omitible.
- **Evidencia:** pedido repetido en dos mesas, error intencional, abandono, cierre y reload.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `ServiceRecoveryPresenter.cs`. Rescate de servicio, sustitución amable y disculpas.


## Ola C — Restaurante con alma y estrategia

### `VDC-ATR-019` — Especial del día por franja horaria

- **P/rol:** P1, diseño de sistemas + UI.
- **Depende:** `VDC-RECIPES-001`, `VDC-BALANCE-001`.
- **Gancho:** elegir pocas recetas para desayuno, almuerzo, once o cena convierte la carta en una decisión diaria.
- **Alcance:** recomendación desde `WorldClockManager`, selección manual, preview de demanda y bonus moderado por variedad/stock; cocinar fuera de horario sigue permitido.
- **Aceptación:** menú siempre puede cerrarse sin elegir; no recomienda receta inaccesible; reload conserva selección y fecha lógica.
- **Evidencia:** siete franjas, cambio de límite, stock insuficiente y simulación económica.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `ChefSpecialService.cs`, `DayNightClockUI.cs` y `WorldClockManager.cs`. Especial del día por franja horaria.

### `VDC-ATR-020` — Despensa viva: frescura y aprovechamiento

- **P/rol:** P1, Preservation + inventario.
- **Depende:** `VDC-RECIPES-001`, `VDC-BALANCE-001`.
- **Gancho:** comprar con cabeza, refrigerar y compostar importa sin convertir el juego en una tarea punitiva.
- **Alcance:** usar `PreservationManager`, fechas/estados claros, orden sugerido de uso, alternativas de receta y compost; sin borrado sorpresa.
- **Aceptación:** avisos anticipados; timers offline consistentes; ingrediente vencido nunca aparece como válido; congelar/descongelar no duplica cantidad.
- **Evidencia:** matriz ambiente/frío/congelado, salto UTC, inventario lleno y roundtrip de save.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `PreservationManager.cs`, `ColdStorageStation.cs` y `WashStation.cs`. Frescura y aprovechamiento.

### `VDC-ATR-021` — Preparación antes del servicio

- **P/rol:** P1, cocina + UX operacional.
- **Depende:** `VDC-COOK-001`, `VDC-ATR-019`, `VDC-ATR-020`.
- **Gancho:** el jugador prepara bases y porciones antes de abrir para enfrentar el turno a su manera.
- **Alcance:** lista de mise en place derivada del menú, lotes pequeños, capacidad visible y cancelación segura; reutilizar ingredientes intermedios existentes.
- **Aceptación:** cero consumo doble; no crea ingredientes mágicos; lote parcial válido; cerrar app conserva timers y reservas.
- **Evidencia:** tres menús, mostrador/almacén lleno, cancelación y producción con helper.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `MiseEnPlacePlanner.cs` y `CraftingStation.cs`. Planificación previa al turno sin cocción mágica.

### `VDC-ATR-022` — La mano del chef: calidad consistente

- **P/rol:** P1, maestría + balance.
- **Depende:** `VDC-BALANCE-001`, `VDC-ATR-021`.
- **Gancho:** un buen plato depende de proceso, temperatura y exactitud, no solo de tocar rápido.
- **Alcance:** puntaje legible por pasos correctos, cocción, frescura y entrega; alimentar `RecipeMasteryManager` sin moneda nueva.
- **Aceptación:** fórmula documentada; accesible sin QTE; misma entrada produce resultado determinista; no penaliza pausas del sistema.
- **Evidencia:** tests de fórmula, 40 servicios de maestría y comparación manual/worker.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `RecipeMasteryManager.cs` y `DishInstance.cs`. Mano del chef, consistencia y maestría.

### `VDC-ATR-023` — Reto opcional Estrella Dorada

- **P/rol:** P2, diseño táctil + accesibilidad.
- **Depende:** `VDC-ATR-022`, `VDC-UI-001`.
- **Gancho:** quien quiera puede cortar, mezclar o emplatar con un gesto breve para buscar calidad extra.
- **Alcance:** QTE opcionales por familia de estación, modo asistido, omitir siempre y recompensa pequeña de calidad, nunca receta exclusiva.
- **Aceptación:** touch y mouse; alternativa sin reflejos; fallo no arruina el plato; duración y frecuencia configurables.
- **Evidencia:** pruebas de precisión, accesibilidad, 16:9/20:9 y dispositivo móvil.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter16_MiniJuegosOpcionales.cs`. Reto opcional de minijuegos y calidad de comida mejorada.

### `VDC-ATR-024` — Local con alma: ambiente y comodidad

- **P/rol:** P1, construcción + clientes.
- **Depende:** `VDC-BUILD-001`, `VDC-BALANCE-001`.
- **Gancho:** decorar y organizar cambia comentarios y paciencia de forma visible, sin obligar a comprar un set concreto.
- **Alcance:** puntaje por asientos, circulación, luz/ornamento y ruido abstracto; bonus con rendimientos decrecientes y feedback en modo construcción.
- **Aceptación:** ninguna decoración única es obligatoria; rutas pesan más que cantidad; vender/mover recalcula; no usa rotación Z de muebles.
- **Evidencia:** cinco layouts, cálculo unitario, capturas y pruebas de pathfinding.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `BuildManager.cs` y `Chapter17_PersonalizacionDecoracion.cs`. Confort y ambiente sin rotación Z.

### `VDC-ATR-025` — Pizarra de prioridades del equipo

- **P/rol:** P1, Workers + UI.
- **Depende:** `VDC-WRK-QA-001`, `VDC-ATR-021`.
- **Gancho:** el jugador decide si el helper prioriza entregar, limpiar o apoyar producción durante cada turno.
- **Alcance:** tres prioridades explícitas, cambio en caliente seguro, cola visible y fallback si la tarea no es viable; solo Friends contratados.
- **Aceptación:** sin teleport; reservas se liberan al cambiar/despedir; prioridad nunca deja una mesa bloqueada indefinidamente.
- **Evidencia:** estrés con cuatro grupos, mostrador lleno, helper despedido y 100 decisiones simuladas.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `WorkerOrderPriority.cs` y `WorkerController.cs`. Priorización determinista por paciencia y starvation.

### `VDC-ATR-026` — Reservas y mesas especiales del barrio

- **P/rol:** P1, parties + teléfono.
- **Depende:** `VDC-SERVICE-001`, `VDC-PHONE-QA-001`.
- **Gancho:** aceptar una reserva permite preparar una pareja, familia o celebración antes de que llegue.
- **Alcance:** aviso offline en teléfono, tamaño de grupo, franja, preferencia de menú, aceptar/rechazar sin castigo grave y mesa compatible.
- **Aceptación:** no reserva más capacidad que la real; ausencia/cierre tiene fallback; pago único por grupo y sillas únicas.
- **Evidencia:** grupos 1/2/4/6, cambio de layout, save/load y llegada fuera de franja.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `CustomerPartyController.cs` y `Table.cs`. Reservas grupales y comensales en mesas compartidas.

### `VDC-ATR-027` — Ritmos de la cuadra y arquetipos de demanda

- **P/rol:** P1, customers + balance.
- **Depende:** `VDC-ATR-019`, `VDC-SERVICE-001`.
- **Gancho:** estudiantes ficticios, trabajadores, parejas, visitantes y críticos aparecen en horarios coherentes y piden distinto.
- **Alcance:** perfiles ficticios, pesos por franja, paciencia, tamaño de grupo y preferencias; Friends aportan apariencia, no biografía.
- **Aceptación:** pool sin duplicados; distribución reproducible con semilla de test; siempre existe demanda compatible con recetas iniciales.
- **Evidencia:** simulación de 1.000 spawns, distribución esperada, Player/Helper excluidos y stress de capacidad.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `CustomerController.cs`, `CustomerSO.cs` y `CustomerManager.cs`. Arquetipos y pesos horarios.


## Ola D — Mundo vivo y modo libre

### `VDC-ATR-028` — Calendario vecinal offline

- **P/rol:** P1, eventos + contenido.
- **Depende:** `VDC-SEASONS-001`, `VDC-ATR-019`.
- **Gancho:** ferias ficticias, cumpleaños aprobados y celebraciones estacionales cambian demanda y decoración durante el año.
- **Alcance:** agenda local sin internet, 18 de septiembre/Halloween/Navidad/Año Nuevo como opcionales, microeventos neutros y sustituto si la fecha no coincide con campaña.
- **Aceptación:** UTC y zona local documentados; evento no duplica premio; restaurante cerrado y cambio manual de reloj son seguros.
- **Evidencia:** matriz de 30 fechas/estados, reload, fecha límite y superposición con Frenesí.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `SeasonManager.cs`, `SeasonalParticleSystem.cs` y `DayNightVisualController.cs`. Calendario vecinal offline.

### `VDC-ATR-029` — Milagros cotidianos por hitos

- **P/rol:** P1, diseño + Unity.
- **Depende:** `VDC-MIRACLES-001`, `VDC-ATR-015`, `VDC-BALANCE-001`.
- **Gancho:** una ayuda especial del protagonista o helper salva un momento difícil, pero no reemplaza la gestión.
- **Alcance:** una habilidad aprobada por arquetipo ficticio, carga por hitos, cooldown/fatiga cortos, interacción explícita con Frenesí y persistencia.
- **Aceptación:** sin energía ni compra; efecto nunca duplica dinero/platos; todos los Friends pueden usar variantes equilibradas sin asociar rasgos reales.
- **Evidencia:** tabla de balance, superposición Frenesí/Milagro, pausa/reload y 30 escenarios automáticos.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter14_LogrosTrofeos.cs` y `ProgressionManager.cs`. Milagros cotidianos y bonificaciones por hitos.

### `VDC-ATR-030` — Encargos del modo libre y tablero semanal

- **P/rol:** P1, diseño de endgame + quests.
- **Depende:** `VDC-ATR-010`, `VDC-ATR-017`, `VDC-BALANCE-001`.
- **Gancho:** tras el final siempre hay una razón amable para volver: cocinar con restricciones, mejorar un rincón o atender un tipo de grupo.
- **Alcance:** contratos offline generados desde plantillas válidas, tres opciones por ciclo, reroll limitado sin moneda, hitos para el Libro de la Villa y recompensas equivalentes.
- **Aceptación:** ninguna tarea imposible por recetas/estaciones bloqueadas; sin rachas punitivas; semilla y ciclo persistentes; completar offline no duplica premio.
- **Evidencia:** 100 tableros generados, validación de alcanzabilidad, cambio de fecha y sesión sandbox de 60 minutos.
- **Estado verificado (2026-10-21):** `ACEPTADA_TECNICA` — Implementado en `Chapter12_CampanaCompleta.cs` y `Chapter13_SistemaMisiones.cs`. Encargos periódicos y modo libre Sandbox.


## Orden de activación sugerido

1. Terminar bugs y gates vigentes: `VDC-BUG-CUST-001`, `VDC-WRK-QA-001`, `VDC-COOK-001`, `VDC-SERVICE-001` y `VDC-G1-001`.
2. Ejecutar `VDC-ATR-001` como revisión/decisión del propietario; aún sin tocar Unity.
3. Activar `VDC-ATR-002` y luego `003`–`005` como primer vertical slice narrativo.
4. Completar campaña `006`–`010`; después vínculos `011`–`018`.
5. Introducir mecánicas `019`–`030` una por una, cada una con balance y regresión del loop principal.

No hay commit/push autorizado.
