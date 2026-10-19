# VILLA DEL CHEF — Auditoría de oportunidades, mecánicas distintivas e historias de usuario

**Fecha:** 19 de octubre de 2026  
**Repositorio auditado:** `https://github.com/seba5010/My-project`  
**Snapshot revisado:** `main@7325830111d509a66e5badfccd8fa135ececd8fe`  
**Motor documentado:** Unity 6000.6.2f1  
**Estado:** PROPUESTA Y PLANIFICACIÓN. No son implementaciones nuevas, no se ha ejecutado Unity en esta auditoría y no se ha escrito ni publicado nada en GitHub.  
**Relación:** complemento del archivo `Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md`; no sustituye el GDD, Documento Maestro ni las bitácoras.

## 0. Objetivo del documento

Transformar la colección actual de sistemas (restaurante, recetas, clientes, NPC, comercio, cultivo, huerto, móvil, maestría y misiones) en experiencias jugables con consecuencias, memoria narrativa y una personalidad propia inspirada en la Vicuña contemporánea, sin convertirlo en un proyecto interminable. **Prioridad: terminar una vertical slice de restaurante y la cuadra cercana**; la ciudad amplia, online y multijugador siguen después de 1.0.

### Decisiones base que deben respetarse

1. Jugador escoge protagonista y este no cambia dentro de la partida; el ayudante sí es intercambiable. No asignar historias biográficas reales a Friends que representen personas reales sin permiso.
2. Juego acogedor: sin energía, gemas ni tickets; CLP/pesos/lukas como presentación de la única moneda; no castigarlo por jugar sin conexión, sin entrar a diario o por decorar.
3. Pixel art propio, escala coherente, sprite sheets originales preservados, perspectiva visual isométrica 2.5D, grilla/colisiones accesibles y UI legible en móvil.
4. Comerciante y plato usan IDs canónicos, sin sustituir assets ni perder GUID. Cuadros de diálogo breves; sin servicio de IA generativa externo para escribirlos en runtime.
5. La plaza se documenta fielmente y es un referente urbano; no mover cocina ni mesas al interior de la plaza. Solo una cuadra jugable cerca del restaurante en primera versión.
6. Toda mecánica propuesta tiene modo recuperable, no bloquea permanentemente recetas ni dispara recompensas más de una vez.

## 1. Auditoría por dominios: existente, brecha y oportunidad

| Dominio | Evidencia de código/documentación en el snapshot | Brecha que merece atención | Dirección recomendada |
|---|---|---|---|
| Clientes | `CustomerController`: selección de platos, espera, propina, abandono; `CustomerSO`: arquetipos, paciencia, tres diálogos | Ninguna relación durable de cliente habitual explícita ni pizarra narrativa | Historias de clientela recurrente + reseñas ligadas al servicio |
| Pedido y grupos | `Table.pendingDinerOrders`; `CustomerPartyController`; `GameEvents.OnCustomerOrdered` | El pedido puede ser funcional pero sin decisión narrativa o seguimiento central detallado | Comandas con memoria y recuperación ante faltantes; conservar IDs originales |
| Ayudante | `WorkerController`, `WorkerProductionPlanner`: recoge, cocina y prepara | Priorización flexible y personalización guiada todavía requieren diseño y QA | Rutinas configurables y consejos del ayudante sin magia ni teletransporte |
| Cocina y catálogo | `RecipeManager`, `CookingStation`, `CraftingManager`, `PreservationManager`; `PRODUCTION_CATALOG.md` | Secuencias técnicas necesitan razón narrativa y presentación acogedora | Mise en place, calidad voluntaria, rescate de ingredientes, menú especial manual |
| Huerto | `FarmingManager` y `CropPlot` con tiempos, cosecha y compost | Falta vincular calendario/cosecha con demandas y relatos | Temporadas locales ficticias y cadenas de abastecimiento |
| Reloj y ritmo | `WorldClockManager` con franjas, `FrenzyManager` con racha/período | Demanda muy cuantitativa; oportunidades de jornadas reconocibles | Turnos con atmósfera y pequeños hitos de barrio |
| Progreso | `RecipeMasteryManager` con 5 estrellas por 3/8/15/25/40 servicios pagados; `ExpansionManager` | Estrellas progresan, pero la mejora visible del local puede ser más emotiva | Identidad culinaria + álbum de hitos, sin cambiar umbrales actuales |
| Comercio y comunidad | `VendorController`, `QuestManager`, 7 comerciantes y 21 quests de arco recién incorporados | Arcos están escritos/codificados, pero falta conexión emocional dentro del salón y validación Play Mode | Pedidos cruzados, apariciones de comerciantes como clientes solo si reglas de rol lo permiten |
| Narrativa | Biblas: 12 capítulos, 'El cuaderno sin portada', 7 arcos ficticios | Propuesta documental no equivale a implementación de campaña ni cuaderno interactivo | Cuaderno como eje optativo y episodios pequeños entre turnos |
| Teléfono | `PhoneUIController`, `PhoneShopService`, radio, tienda, chat local y paquetes | Chat narrativo y notificaciones de eventos no están ligados al mundo plenamente | Mensajería ficticia offline que notifique encargos, reseñas y recuerdos |
| Construcción | `BuildManager`, `GridManager`, `ExpansionManager` | Decorar puede sentirse aislado de decisiones de servicio | Diseño del local con rutas, comodidad legible y fotos antes/después |
| QA y dispositivos | Suites EditMode y capturas aisladas; faltan recorridos finales y Android físico | Muchos 'IMPLEMENTADO' aún no son 'JUGABLE APROBADO' | Vertical slice comprobada tras último cambio y Play Mode de todos los bucles |

### Distinción fundamental entre ideas anteriores y nuevas

**Ya existe como idea aprobable/documentada, NO presentar como invención recién descubierta:** «El cuaderno sin portada» (`10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md`), 12 capítulos, Especial del Chef manual (`IDEAS_BACKLOG.md` #002), QTE opcional Estrella Dorada (#003), mercader ambulante (#001), álbum fotográfico y historias de relaciones cruzadas. Proponemos aquí **cómo convertirlas en mecánicas testeables y conectarlas a código**.

**Extensiones nuevas propuestas en este informe:** huella de clientes frecuentes por arquetipo/ID ficticio, tablero de reseñas contextuales, compensación dialogada antes de abandono, identidad emergente del restaurante por estadísticas, teléfono de encargos del barrio, planificación de mise en place y rutinas de ayudante con políticas controlables.

## 2. Banco de mecánicas distintivas (14 sistemas propuestos)

### MX-01 — «La mesa recuerda» (P1, impacto alto, costo medio)
Clientes ficticios recurrentes dejan una pequeña memoria por ID: plato favorito, última experiencia y frecuencia. Al volver, saludan de forma distinta, pueden probar plato nuevo o comentar el cambio de decoración; ningún bonus irreal a la economía. Empezar con tres perfiles de ficción canónicos. **Ejemplo:** «¿Te acuerdas de la última vez? Hoy me tinca probar algo distinto». *Conecta:* `CustomerSO`, `CustomerManager`, `SaveData`, `DialogueManager`, `OnCustomerServed`. *Riesgo:* el pool reutiliza GameObjects; jamás guardar `GetInstanceID` ni inferir datos íntimos de Friends reales.

### MX-02 — «La comanda cuenta una historia» (P1, alto, medio)
Algunas órdenes aceptadas pueden activar microepisodios autorizados: una receta por un recuerdo, turista que busca ingrediente local, vecino que pide ayuda. Siempre se elige una receta válida; la línea narrativa no modifica silenciosamente el pedido ni perjudica al cliente. **Ejemplo:** «Mi abuela hacía una sopa parecida; ¿tú cómo la preparas?». *Conecta:* `Table`, `CustomerController`, `QuestManager`, `RecipeManager`. **No crea eventos NPC infinitos**: usar biblioteca de `CustomerMomentSO` de texto escrito.

### MX-03 — «Rescate de servicio» (P0/P1, alto, medio)
Cuando falta ingrediente, un panel explica la causa y ofrece opciones legítimas: comprar a vecino, preparar sustituto compatible si existe receta autorizada, posponer sin perder una comanda por un clic o avisar cortésmente si la regla de diseño permite cancelación. Si el cliente acepta cambio, nueva selección y ticket se actualizan transaccionalmente; nunca regalar ingredientes, recargar paciencia gratis repetidamente ni cobrar dos veces. *Conecta:* `RecipeManager`, `InventoryManager`, `VendorController`, `WorkerProductionPlanner`, `Table`.

### MX-04 — «La pizarra del chef» (P1, alto, bajo-medio)
Permitir elegir 1 plato destacado desbloqueado y físicamente producible para el turno; indicar inventario, insumos faltantes y demanda prevista. Mantener independientes los 1–3 destacados automáticos del reloj hasta decidir cómo convergen; evitar doble bonificación. El backlog ya propone plato del día; esta es su concreción UX. *Conecta:* `WorldClockManager`, `RecipeManager`, `HUDController`, `PhoneUIController`. No exigir día real ni ingresar a diario.

### MX-05 — «Preparar la mise en place» (P1, alto, medio)
Antes de abrir, panel accesible muestra pedidos previsibles según carta/franja, insumos, utensilios y lotes preelaborables reales. Botón «Planificar», no «cocinar todo mágicamente». Ayudante contratado puede recibir tareas explícitas con rutas válidas si sigue activo; se respeta capacidad de mesas y mostrador. *Conecta:* `WorldClockManager`, `InventoryManager`, `CraftingManager`, `PreservationManager`, `WorkerController`.

### MX-06 — «El cuaderno sin portada» (P1, altísimo valor narrativo, costo medio)
Implementar la propuesta documental como colección de páginas ganadas por eventos efectivos: primera compra a Elena, 1ª receta regional preparada/pagada, completar arco Bruno, cerrar turno comunitario. Al abrir cada página hay un recuerdo ficticio corto, ilustración e información culinaria diferenciada de hechos patrimoniales con fuente. El progreso no sustituye ni obliga a completar los 21 quests existentes. *Conecta:* `QuestManager`, `RecipeMasteryManager`, `GameEvents`, `SaveData`, `PhoneUIController` o diario. **No atribuir autoría de recetas o citas inventadas a Gabriela Mistral.**

### MX-07 — «La cuadra conversa» (P1/P2, alto, medio)
Una vez por hito, proveedores intercambian encargos reales de juego con otro comerciante y el restaurante: Elena + Tomás para la once, Bruno + Lucas para equipo de frío, Sofía + mesa de clientes para atención. Aprovechar 7 NPC / 21 quests, no crear una segunda base de quests. Solo show breve al principio/final del turno. *Conecta:* `QuestManager` + `VendorSO` + `NPCSO` + `GameEvents`.

### MX-08 — «Ayudante con oficio» (P1, alto, medio-alto)
Tres **políticas configurables**, no biografías de Friends: (a) reparto urgente, (b) cocinar platos de comanda, (c) limpiar/recoger. Sugerencias de cambio al acumular trabajo; el usuario puede delegar pero sigue libre de servir manualmente. Mostrar causas de bloqueo ('faltó palta', 'pasillo ocupado') en vez de error silencioso. Sin inventario infinito ni priorización que ocasione hambre evitables. *Conecta:* `WorkerController`, `WorkerProductionPlanner`, `KitchenActor`.

### MX-09 — «Buen uso de cada ingrediente» (P1, alto, bajo-medio)
Conectar alimentos por caducar, cadena de frío y compost a decisiones de menú. Miniinforme de 'aprovechaste 3 tomates en recetas disponibles' y misión optativa 'cocina con lo que hay'. Jamás ofrecer comida echada a perder como segura. *Conecta:* `PreservationManager`, `FarmingManager`, `RecipeManager`.

### MX-10 — «El barrio opina» (P1, alto, bajo)
Un tablón de reseñas ficticias en el teléfono o a la salida del turno: 1–3 frases basadas en eventos reales (tiempo de espera, exactitud, calidad de ingrediente, limpieza). No inventar notas de supuestos jugadores reales ni castigar con reputación adicional por una reseña. **Ejemplo:** «Los platos salieron al tiro, aunque la mesa demoró en limpiarse». *Conecta:* `OnCustomerServed`, `CustomerSO`, `EconomyManager`, `PhoneUIController`.

### MX-11 — «Identidad de tu restaurante» (P2, muy alto, medio)
El juego reconoce estilos emergentes por estadísticas (ej. familiar, tradicional, servicio ágil, huerta y cocina regional). Muestra títulos puramente narrativos, decoración o visitas opcionales, sin forzar una clase fija de restaurante ni añadir monedas. Las puntuaciones deben ser transparentes y basadas en datos reales; nunca restar progreso por dedicar tiempo a construcción. *Conecta:* `RecipeMasteryManager`, `ExpansionManager`, `CustomerManager`, `SaveData`.

### MX-12 — «Radio de la Villa» (P2, medio-alto, medio)
Desde la app Música/Radio Local, noticias ficticias de 1 frase sobre hechos confirmados por la partida: 'Hoy el restaurante presentó su primera receta de horno' o 'Elena prepara un encargo'. Solo texto/sonidos con licencia, cacheados/offline, opcionales y sin fingir transmisiones reales de una radio de Vicuña. No requiere Spotify/YouTube ni red. *Conecta:* `CustomRadioManager`, `PhoneUIController`, `GameEvents`, `QuestManager`.

### MX-13 — «Jornadas con carácter» (P2, alto, medio)
Variaciones preparadas de desayuno, almuerzo, once y cena; ferias ficticias de la cuadra, celebraciones temáticas, cumpleaños NPC aprobados. Aportan diálogos, decoración temporal, recetas destacadas y afluencia razonable. Reglas de disparo según reloj interno, no fechas del teléfono obligatorias, y sin eventos que generen pedidos imposibles. Frenesí ya existe: debe ser anticipable, no duplicarlo como otro manager de aumento de clientela. *Conecta:* `WorldClockManager`, `FrenzyManager`, `QuestManager`.

### MX-14 — «Postales del primer local» (P2, alto emocional, medio)
Cada hito visual muestra 'antes/después' del restaurante (primera mesa, primer ayudante, expansión, 5★). Pueden guardarse como datos de layout + foto opcional capturada con consentimiento del jugador, sin autogenerar archivos enormes ni depender de cloud. Si es captura, implementar almacenamiento y permisos Android con QA. *Conecta:* `BuildManager`, `RecipeMasteryManager`, `SaveData`, `PhoneUIController`.

## 3. Historias de usuario (sin duplicar HU-001..018 de Comandas/Paciencia)

Prefijo **VC-E** para nuevas historias. `P0` = necesario para demo sólida, `P1` = fortalece alpha, `P2` = beta/contenido diferido. Debe registrarse `PROPUESTA` hasta su aprobación.

### VC-E01 — Ver bloqueo de receta en comanda (P0, Servicio)
**Historia:** Como jugador quiero saber qué ingrediente o estación falta para una orden, para resolverla sin adivinar.  
**Dependencias:** Pedido real, estado de receta y panel de comandas.  
**Criterios de aceptación:** Si falta insumo, se muestra ID/nombre real, cantidad y forma viable de obtenerlo; no orden imposible; no compra automática; desaparece el bloqueo al resolverlo.

### VC-E02 — Rescatar orden sin corrupción (P0, Servicio)
**Historia:** Como jugador quiero actuar ante un pedido bloqueado, para no perder reputación por un fallo de información.  
**Dependencias:** VC-E01, reglas de cambio de pedido aprobadas.  
**Criterios de aceptación:** Si se cancela/cambia, reserva original se libera una sola vez; no doble saldo/XP; último pedido vigente es el único entregable.

### VC-E03 — Resumen al cierre del turno (P0, Servicio)
**Historia:** Como jugador quiero saber cuántos pedidos completé y abandoné, para entender mi desempeño.  
**Dependencias:** OnCustomerServed, RestaurantOperatingManager.  
**Criterios de aceptación:** Estadísticas de turno derivadas de eventos auténticos y tickets finales; sin inventar clientes; no se reinicia indebidamente al cerrar/reabrir.

### VC-E04 — Clientes habituales ficticios (P1, Narrativa)
**Historia:** Como jugador quiero reconocer tres clientes que regresan, para sentir que el barrio recuerda mi restaurante.  
**Dependencias:** CustomerSO, CharacterSO: roles no invasivos.  
**Criterios de aceptación:** Cada perfil usa ID estable, receta preferida y 3 estados narrativos; no depende de nombre real de Friend; save antiguo carga.

### VC-E05 — Diálogo reacciona a servicio anterior (P1, Narrativa)
**Historia:** Como cliente habitual quiero comentar un servicio previo, para que mis visitas evolucionen.  
**Dependencias:** VC-E04, event history bounded.  
**Criterios de aceptación:** El diálogo concuerda con estado real, no repite línea inmediata, no menciona memoria inexistente.

### VC-E06 — Momentos asociados a comandas (P1, Narrativa)
**Historia:** Como jugador quiero que algunas órdenes cuenten historias pequeñas, para que cocinar tenga contexto.  
**Dependencias:** CustomerMomentSO propuesto, QuestManager.  
**Criterios de aceptación:** Una línea por momento, precondición cumplida, no pausa actividad, historia omitible, token de recompensa único.

### VC-E07 — Elegir destacado del turno (P1, Carta)
**Historia:** Como dueño quiero seleccionar mi plato especial, para influir de forma transparente en la demanda.  
**Dependencias:** WorldClockManager, RecipeManager.  
**Criterios de aceptación:** La receta se puede producir/desbloquear; botón elegir/cancelar; no invalida especiales anteriores sin ADR; probabilidades auditables.

### VC-E08 — Preparación anticipada guiada (P1, Cocina)
**Historia:** Como chef quiero planificar ingredientes y elaboraciones al abrir, para evitar esperas innecesarias.  
**Dependencias:** InventoryManager, CraftingManager, VC-E07.  
**Criterios de aceptación:** Predicción es sugerencia, no garantiza demanda; costos/cantidades reales; preparación respeta estación, tiempo y capacidad.

### VC-E09 — Plato óptimo voluntario (P1, Cocina)
**Historia:** Como jugador quiero usar un minijuego corto opcional en algunas recetas, para mejorar calidad sin obligar a jugar rápido.  
**Dependencias:** IDEAS_BACKLOG #003, CookingStation.  
**Criterios de aceptación:** Sin minijuego el plato sale válido; calidad adicional tiene bonificación pequeña y limitada; acceso alternativo para jugadores con dificultades motoras.

### VC-E10 — Aprovechar lo que pronto vence (P1, Huerto)
**Historia:** Como jugador quiero recomendaciones de recetas con stock próximo a vencer, para reducir desperdicios.  
**Dependencias:** PreservationManager, RecipeManager.  
**Criterios de aceptación:** Nunca sugerir comida estropeada; no forzar servicio; receta compatible; saldo e insumo descontados una vez.

### VC-E11 — Huerta y once coordinadas (P2, Huerto)
**Historia:** Como jugador quiero un encargo que conecte siembra, cosecha y una once, para sentir continuidad entre sistemas.  
**Dependencias:** CropPlot, FarmingManager, WorldClockManager.  
**Criterios de aceptación:** Ruta realizable sin esperar excesivamente, alternativa para el primer turno, guardado UTC correcto.

### VC-E12 — Encargo cruzado de dos vecinos (P1, Comercio)
**Historia:** Como jugador quiero recibir una misión que involucre dos comerciantes existentes, para conocer sus relaciones.  
**Dependencias:** QuestManager + arcos actuales.  
**Criterios de aceptación:** No crea NPC duplicado; productos del catálogo real; objetivo válido; pago/transacción idempotente.

### VC-E13 — Encontrar el cuaderno sin portada (P1, Historia)
**Historia:** Como jugador quiero descubrir una libreta antigua del restaurante, para dar sentido a mis avances.  
**Dependencias:** Campaña cap. 1-3 propuesta, SaveData.  
**Criterios de aceptación:** Revelación optativa contextual; no fuerza ruta ni afirma que es documento histórico; guardar/cargar conserva desbloqueo.

### VC-E14 — Completar páginas mediante acciones (P1, Historia)
**Historia:** Como jugador quiero obtener recuerdos al cocinar, servir y ayudar a vecinos, para construir una historia viva.  
**Dependencias:** VC-E13, QuestManager, GameEvents.  
**Criterios de aceptación:** Primeras 5 páginas tienen trigger real, fuente y flag; una sola recompensa/activación; se reabren sin duplicar.

### VC-E15 — Decisiones con consecuencia visible (P2, Historia)
**Historia:** Como jugador quiero elegir entre dos maneras honestas de resolver un encargo, para sentir que mi restaurante tiene personalidad.  
**Dependencias:** Biblio 12 capítulos y ADR narrativa.  
**Criterios de aceptación:** Ambas rutas mantienen progreso principal; diálogos/visuales variables; sin bloqueo permanente ni doble premio.

### VC-E16 — Definir prioridad de trabajo (P1, Ayudante)
**Historia:** Como jugador quiero escoger Repartir, Cocinar o Limpiar como prioridad del ayudante, para delegar de forma comprensible.  
**Dependencias:** WorkerController y planner.  
**Criterios de aceptación:** Solo helper contratado; un perfil activo; respeta reservas, ruta física y prioridad crítica de platos ya preparados.

### VC-E17 — Mostrar motivo de bloqueo (P1, Ayudante)
**Historia:** Como jugador quiero saber por qué mi ayudante no actúa, para corregir el problema sin inspeccionar código.  
**Dependencias:** VC-E16.  
**Criterios de aceptación:** Informa estación/ruta/stock/mostrador con datos reales; sin mensajes por frame; nunca revela excepción interna al jugador.

### VC-E18 — Recibir reseña de servicio (P1, Comunidad)
**Historia:** Como jugador quiero leer un comentario al terminar un turno, para ver qué hice bien o debo mejorar.  
**Dependencias:** VC-E03, events.  
**Criterios de aceptación:** Frases generadas desde datos reales sin IA online; máximo 3 reseñas/turno; sin reputación adicional ni duplicación.

### VC-E19 — Visita sorpresa de vecino (P2, Comunidad)
**Historia:** Como jugador quiero que un comerciante me visite en un momento apropiado, para sentir que las tiendas y el restaurante están conectados.  
**Dependencias:** Roles de NPC, CustomerManager.  
**Criterios de aceptación:** Visita solo con prefabs/roles autorizados, sin convertir por defecto a mercantes en CustomerSO; nunca se duplica un NPC en escena.

### VC-E20 — Recibir encargo local offline (P1, Teléfono)
**Historia:** Como jugador quiero recibir un mensaje del barrio desde el teléfono, para descubrir una pequeña actividad opcional.  
**Dependencias:** QuestManager, PhoneUIController.  
**Criterios de aceptación:** Mensajes en cola local, no simula envío a usuarios de verdad; abre misión real; no duplica recompensas; bandeja sin notificaciones persistentes falsas.

### VC-E21 — Conocer lo ocurrido por radio local (P2, Teléfono)
**Historia:** Como jugador quiero escuchar o leer titulares ficticios de mis logros, para percibir cambios en mi entorno.  
**Dependencias:** CustomRadioManager, VC-E03.  
**Criterios de aceptación:** Solo titulares apoyados por flags reales, sin afirmar emisora real ni depender de streaming; no interrumpe control.

### VC-E22 — Jornada de once temática (P2, Jornadas)
**Historia:** Como jugador quiero preparar un menú de once con decoración y clientes adecuados, para que los horarios se sientan diferentes.  
**Dependencias:** WorldClockManager, QuestManager.  
**Criterios de aceptación:** Recepción sincronizada al reloj del juego; menú viable; evita penalizar por no asistir; vuelve al estado normal.

### VC-E23 — Descubrir estilo del local (P2, Restaurante)
**Historia:** Como jugador quiero ver un título descriptivo de mi restaurante según mis decisiones, para valorar mi progreso.  
**Dependencias:** SaveData/maestría, métricas acotadas.  
**Criterios de aceptación:** Títulos basados en estadísticas transparentes, sin clase irrevocable ni moneda nueva.

### VC-E24 — Recordar primer y último diseño (P2, Restaurante)
**Historia:** Como jugador quiero comparar la evolución del local, para celebrar que creció desde dos mesas.  
**Dependencias:** BuildManager, álbum.  
**Criterios de aceptación:** Captura opcional o representación liviana, no rompe datos al mover muebles; al desactivar permiso de foto el juego sigue íntegro.

## 4. Una jornada que demuestra por qué estas mecánicas se conectan

1. **08:00, apertura (franja de desayuno)**. El jugador mira «Comandas», selecciona un destacado real y decide qué ingredientes preparar con tiempo. El huerto muestra lo cosechable y Elena ofrece verduras de su catálogo.
2. **09:00, primer habitual ficticio**. La vecina recuerda una visita (solo si ese dato está guardado), pide un plato real y dice una línea. Icono/temporizador/pizarra aparecen sin bloquear el control.
3. **09:20, falta un procesado**. La comanda indica 'falta ingrediente elaborado X'; el ayudante contratado puede hacer la etapa físicamente si hay stock y estación, o el jugador va a la tienda si es viable. Ningún ingrediente aparece mágicamente.
4. **11:00, visita narrativa**. Un comerciante autorizado envía un pequeño encargo en el teléfono, pero no fuerza abrir la app ni detener el turno. El jugador puede hacerlo más tarde.
5. **12:30, almuerzo lleno**. El Frenesí existente aumenta la presión, pero las alertas y el ayudante muestran prioridad real. Un cliente enfadado abandona solo cuando su propio temporizador llega a cero; la penalización no se duplica.
6. **17:00, once de barrio**. Completar un arco de compra más servicio abre una página de «El cuaderno sin portada», marcada como ficción. No se requiere visitar una plaza grande.
7. **Al cierre**. Se presentan tres datos reales: pedidos entregados, pedidos perdidos y tiempo promedio de atención, además de una reseña basada en esos eventos. El jugador puede mirar una postal de la evolución del local.

**Métrica de diseño:** en 30 minutos de juego objetivo, el jugador debería sentir al menos una decisión relevante, dos reacciones distintas de clientes, una conexión con proveedor y una mejora visible. Esto es un OBJETIVO DE PRUEBA, no una medida ya demostrada.

## 5. Arquitectura incremental propuesta

### 5.1. No inventar una segunda simulación

`CustomerController`, `Table`, `CustomerPartyController`, `RecipeManager`, `WorkerController`, `QuestManager`, `SaveManager` y `GameEvents` siguen siendo fuentes principales. Los nuevos componentes **leen estado o reciben eventos**, no reemplazan sistemas establecidos.

**Servicios nuevos propuestos, no existentes verificados:**

| Componente candidato | Función | Qué NO debe hacer |
|---|---|---|
| `CustomerMomentSO` (ScriptableObject) | Plantillas authored de microescenas con condiciones y receta/rol | Ejecutar código arbitrario ni generar texto web |
| `RegularCustomerMemory` serializable | Datos mínimos por `fictionalCustomerID` sobre visita anterior | Guardar referencias Unity o datos personales reales |
| `CustomerMemoryService` | Consultar/actualizar memoria tras cierre legítimo de atención | Crear otro flujo de clientes ni interferir con pool |
| `ServiceRecoveryPresenter` | Opciones de solución mostradas desde estado de pedido y stock | Regalar insumos, aumentar paciencia ilimitadamente |
| `ShiftSummaryService` | Acumular eventos reales del turno y producir informe/reseñas | Otorgar premios de pago por segunda vez |
| `KitchenPrepPlanner` | Estimar insumos y sugerir lotes posibles | Crear producción sin estaciones/tiempo/rutas |
| `VillageNotebookService` | Contabilizar páginas/hitos con claves idempotentes | Duplicar misiones y recompensas de QuestManager |
| `VillageMessageService` | Enviar mensajes ficticios offline vinculados a misiones | Fingir conexión real o acceder a mensajería de terceros |
| `RestaurantIdentityEvaluator` | Calcular estilo narrativo derivado de métricas | Crear monedas o castigos permanentes |

### 5.2. Eventos y guardado

Aprovechar `GameEvents.OnCustomerOrdered`, `OnCustomerServed`, `OnCustomerLeft`, `OnDishReady`, `OnDishDelivered`, `OnQuestCompleted`, `OnRecipeMasteryUpgraded`, `OnMealIntervalChanged`. Si se necesita evento nuevo, agregarlo con contrato estable y tests, **no** recablear en un `Update()` global con búsquedas por escena cada frame.

Agregar a SaveData **solo tras ADR y test de migración**. Mantener archivos `.bak` y versionado. Datos narrativos mínimos propuestos: `regularCustomers` (IDs de ficción y 2–3 atributos), `unlockedNotebookPages`, `completedVillageMoments`, `selectedShiftSpecialRecipeId`, `shiftSummaryLast`, `deliveryMessages`; no persistir referencias a MonoBehaviours ni duplicar `QuestSaveData`.

**Diferenciar cronómetros:** paciencia de cliente usa `Time.deltaTime` del gameplay; reloj de franja del mundo usa su propio ritmo (`WorldClockManager`); tiempos UTC de cultivos/paquetes persisten con sus contratos. No mezclar reloj de la PC con segundos de paciencia.

### 5.3. Cambios en escenas y UX

No crear una pantalla obligatoria por cada mecánica. Integración preferida:
- HUD Comandas: pendiente según especificación hermana HU-001..018.
- Una pestaña «Historias/Libro» accesible desde Misiones o el Teléfono, sin inflar botones permanentes.
- Resumen de turno al cierre: modal breve, se puede omitir.
- Pizarra de especial del chef dentro de cocina/carta: sin tapar controles en 540×960.
- Reseñas y mensajes en teléfono: notificaciones locales acotadas y desactivables.

### 5.4. Riesgos graves que QA debe prevenir

- Persona Friend como cliente y ayudante simultáneamente; no clonar personajes canónicos.
- Recompensa de historia por `OnCustomerServed` invocado dos veces o cargado de save antiguo.
- Desborde de pedidos con mesa grupal y dos comensales que piden idéntica receta.
- Ingrediente agotado, tienda cerrada, nivel insuficiente y ruta bloqueada: la historia no debe bloquear la partida.
- Abrir y cerrar UI varias veces no añade listeners duplicados ni impide control táctil.
- Desbloqueos y visitas comerciales sin pruebas Play Mode se reportan como `IMPLEMENTADO/QA_PENDIENTE`.
- El contador de pedidos no se reinicia cuando se cambia a tienda/chat/pausa si la simulación no reinicia.
- Evitar que juegos retroactivos de save viejo materialicen una docena de notificaciones antiguas.
- Mantener alternativa sin efectos flash, subtítulos legibles y QTE totalmente opcional.

## 6. Sprints recomendados y definición de listo

| Hito | Prioridad | Entrega demo verificable | Bloqueo antes de empezar |
|---|---|---|---|
| S00 — Base congelada | P0 | Registrar commit exacto, pruebas actuales, GUIDs, escena, capturas y responsables, buglist existente | Ninguno |
| S01 — Comandas y paciencia (archivo hermano) | P0 | 10 ciclos completos, grupos, segundo contador, cancelación sin doble cobro | S00 |
| S02 — Rescate, resumen y primera reseña | P0/P1 | Pedido sin stock recuperable, informe 0 duplicados, 3 variaciones reseña | S01 |
| S03 — Un habitual y el especial manual | P1 | Tres visitas de un personaje ficticio y elección del especial legítimo sin alterar maestría | S02 |
| S04 — Ayudante y mise en place | P1 | Stock real, prioridad configurable, reportes de bloqueo, 8 QA actuales del ayudante OK | S01 + suites del ayudante |
| S05 — Cuaderno con 5 páginas + 2 encargos cruzados | P1 | Evento→página→reapertura→guardado sin repetir recompensa, 2 comerciantes conectados | S02 + arcos 7 comerciantes QA |
| S06 — Teléfono de la villa + narrativa de turno | P1/P2 | Mensajes offline reales, reseñas, UX PC/móvil, resumen al cierre | S05 |
| S07 — Identidad, jornadas, álbum y postales | P2 | Eventos controlados y progreso estético sin obligar a login diario | S06 + estabilidad base |
| S08 — Android 1.0 | P0 release | APK instalada y verificada, guardado/migración, 30–60 min, 0 bugs críticos | Al menos S01–S05 + QA integral |

**Gate por historia:** `requirementID`, origen documentado, aprobación/ADR si cambia diseño, branch+SHA, inventario de archivos antes/después, test unitario, Play Mode real, captura UI si aplica, save/load si hay persistencia, pruebas de error, regresión de restaurante, actualización append-only de bitácora y veredicto firmado por QA independiente. Nunca marcar `[x]` por generar archivos sin ejecutar.

## 7. Equipo de agentes propuesto (sin pisarse archivos)

| Agente | Encargo principal | Área reservada recomendada | Entrega |
|---|---|---|---|
| Director / coordinador | Revisar GDD, comparar ideas existentes, aprobar alcance, asignar un sprint a la vez | Solo backlog/ADR/bitácora | Matriz requisito→código→prueba, prioridad, conflictos resueltos |
| NVIDIA / Unity | Sprints P0 de gameplay, escenas, lógica, integración y validación Play Mode | Scripts/Scenes por reserva explícita | Código + prueba/escena reproducible |
| Antigravity / Arte UX | Assets puntuales, narrativa visual, iconos de cliente/cuaderno, accesibilidad | Candidatos nuevos/arte UI separado | Comparativas y referencias; no alterar sprite original |
| OpenCode / apoyo | ScriptableObjects nuevos de contenido, pruebas EditMode, módulos auxiliares sin colisión | Archivos nuevos de narrativas/tests y datos | Tests y contenido sin tocar reservas root |
| Codex / QA independiente | Pruebas malas/bordes, integración narrativa, auditoría de performance y evidencia | QA aislado, documentación append-only | FAIL reproducibles/PASS por SHA, capturas, regresión |
| Dueño del juego | Decidir canon narrativo, tolerancia al reto, arte final y prioridades | Aprobación | Aceptación o corrección concreta antes de publicarlo |

## 8. Matriz QA (nuevas historias)

| ID | Ensayo | Resultado esperado |
|---|---|---|
| QA-E01 | Mismo cliente ficticio visita 3 veces | Memoria precisa, no mezcla entre personajes |
| QA-E02 | Pool reutiliza GameObject por otra identidad | No hereda relato ajeno |
| QA-E03 | Guardar y cargar en cada etapa de recuerdo | Una sola recompensa por página |
| QA-E04 | Cliente pide plato que dejó de estar disponible | Se informa bloqueo o elige opción viable sin regalar stock |
| QA-E05 | Cambiar pedido en mesa de 3 personas | Solo cambia pedido de comensal señalado |
| QA-E06 | Dos clientes piden misma receta | Dos tickets independientes, no dos cobros por un plato |
| QA-E07 | Sin stock, sin dinero ni proveedor disponible | Recuperación comprensible, ningún softlock |
| QA-E08 | Escoger destacado sin estación | No se acepta y explica motivo |
| QA-E09 | Elegir destacado con plato ya preparado | No duplica bonificación ni ignora contrato de mostrador |
| QA-E10 | Frenesí + cliente impaciente + restaurante cerrando | Cierre termina con los presentes, sin nuevo spawn ni timer roto |
| QA-E11 | Ayudante sin stock o ruta cortada | Explicación y regreso Idle, sin teleport |
| QA-E12 | Ayudante despedido en medio de reserva | Suelta reservas y ticket sigue recuperable |
| QA-E13 | Reutilización de ingrediente perecedero | Solo variantes válidas y no vencidas |
| QA-E14 | Evento de cuaderno dispara dos veces | Página única, reward exactamente una vez |
| QA-E15 | App interrumpida durante misión cruzada | Retomar con NPCs/quests correctos, sin reset |
| QA-E16 | Abrir Mensajes del teléfono 20 veces | Sin notificaciones ni callbacks duplicados |
| QA-E17 | Fin de día con cero pedidos | Resumen válido, sin dividir por cero |
| QA-E18 | Menú vertical 540×960 + horizontal 1600×900 | Texto legible y botones sin tapar teléfono/cocina |
| QA-E19 | Usuario ignora evento o historia | La cocina y progreso base siguen disponibles |
| QA-E20 | Migración de partida anterior a contenido narrativo | Restauración íntegra de inventario, monedas, mesas, personaje |
| QA-E21 | Ausencia de internet/Spotify | Teléfono y campaña jugables offline |
| QA-E22 | 30 min con varios grupos y 2 eventos | FPS/GC razonables medidos, sin errores console ni pérdidas de estado |

## 9. Prompt maestro listo para el director en Antigravity/n8n/OpenCode

> Actúa como Director de Juego, Analista Funcional y Coordinador Técnico de **Villa del Chef**. Repositorio `seba5010/My-project`. **No escribas código sin consultar el estado vigente y reservas de archivos.** Lee en este orden: `AGENTS.md`; `Assets/_Projet/Documentation/COORDINACION_ACTUAL.md`; final de `Assets/_Projet/Documentation/AI_SESSION_LOG.md`; GDD Word y Documento Maestro Word; `Investigacion_Vicuna_Unificada_2026.docx` y su alcance de una cuadra; `Character_Narrative_Vitacora.md`; documento de comandas/paciencia; `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` (este documento); `IDEAS_BACKLOG.md`, `ROADMAP.md` y `KNOWN_ISSUES.md`. Prioriza el juego jugable y los bugs conocidos.
>
> 1) Audita el código y marca cada historia `EXISTE`, `PARCIAL`, `PROPUESTA`, `IMPLEMENTADA`, `PLAYMODE_PASS`, `FAIL` o `DIFERIDA`. Un documento o un test de otro commit no equivalen a PASS actual. 2) Detecta duplicados y conflictos entre ideas, maestros, guías y código; propón un ADR por decisión sustantiva (especial manual vs automático, rescate de pedidos, memoria de cliente, dificultad). 3) Construye un backlog de historias VC-E01..24 en orden de dependencia, manteniendo HU-001..018 de comandas. 4) Forma equipo con NVIDIA (Unity/código), Antigravity (arte y UX), OpenCode (datos/pruebas auxiliares), Codex (QA independiente), asignando archivos concretos y evitando edición concurrente. 5) Para el sprint de la iteración, desarrolla cambios mínimos y no destructivos; enlaza a managers y ScriptableObjects existentes y conserva el estilo pixel art 2.5D. 6) Crea tests de éxito/error/borde y prueba Play Mode real; si Unity no puede ejecutarse, deja `QA_PENDIENTE` explícito. 7) Añade evidencia posterior al cambio y bitácora append-only: SHA, archivos, logs, capturas, criterios cumplidos, bugs, riesgos, siguiente dependencia. 8) NO declares el juego al 100%, no alteres GUIDs/partidas/arte fuentes, no ejecutes generadores destructivos, no hagas commit/push sin autorización. 9) Detente y solicita revisión del propietario para decisiones narrativas, costos grandes, integración de arte o cambios irreversibles.
>
> **Primer encargo obligatorio:** S00 y S01 (comandas/temporizador/diálogos en ejecución) antes de intentar los demás sistemas. Luego S02 y S03, con una demo real que enseñe un día del restaurante, cliente recurrente y un diálogo que evoluciona.

## 10. Fuentes específicas del snapshot

- [Repositorio GitHub](https://github.com/seba5010/My-project/tree/7325830111d509a66e5badfccd8fa135ececd8fe)
- [CustomerController](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Customers/CustomerController.cs) + [CustomerSO](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/ScriptableObjects/CustomerSO.cs) + [Table](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Restaurant/Table.cs)
- [FarmingManager](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Managers/FarmingManager.cs) y [PreservationManager](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Managers/PreservationManager.cs)
- [WorldClockManager](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Managers/WorldClockManager.cs) y [FrenzyManager](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Managers/FrenzyManager.cs)
- [RecipeMasteryManager](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs) y [QuestManager](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/Managers/QuestManager.cs)
- [PhoneUIController](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Scripts/UI/PhoneUIController.cs)
- [IDEAS_BACKLOG](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Documentation/IDEAS_BACKLOG.md)
- [BIBLIA_NARRATIVA_Y_MISIONES](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Documentation/PlanIntegral2026/documentacion/02_BIBLIA_NARRATIVA_Y_MISIONES.md)
- [BIBLIA_DE_HISTORIAS_PROFUNDAS](https://github.com/seba5010/My-project/blob/7325830111d509a66e5badfccd8fa135ececd8fe/Assets/_Projet/Documentation/PlanIntegral2026/documentacion/10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md)

**Regla final:** estas propuestas pretenden convertir código existente en momentos memorables. Ninguna debe desplazar el cierre de una cocina/servicio comprobable.
