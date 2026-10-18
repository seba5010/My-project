# Villa del Chef - Historias y Trasfondos de Personajes

## Resumen Ejecutivo

Este documento compila y estructura las historias personales, trasfondos y arcos narrativos de todos los personajes del juego Villa del Chef, basado en la documentación oficial incluyendo:
- BIBLIA_DE_HISTORIAS_PROFUNDAS.md
- BIBLIA_NARRATIVA_Y_MISIONES.md  
- CHARACTERS.md
- AGENTS.md
- AI_SESSION_LOG.md

## 1. Elenco Social Dinámico (Friends Pool)

Los 19 personajes ubicados en `Assets/_Projet/Art/Characters/Friends/` forman el elenco social principal. Cada uno puede asumir tres roles según la partida:

### Roles del Personaje

1. **Player (Protagonista)**: Elegido por el jugador al iniciar partida. Trabaja en el restaurante con uniforme de chef (`ChefBlack` o `ChefWhite`).
2. **Helper (Ayudante)**: Elegido por el jugador para atender mesas o cocinar. Trabaja con uniforme de chef (`ChefBlack` o `ChefWhite`).
3. **Customers (Clientes)**: TODOS los Friends restantes forman el pool principal de clientes que visitan el restaurante como comensales. Visten siempre ropa casual normal (`rnormal` + `movimientos_rnormal`).

### Lista Completa de Friends (19 personajes)

- Alex
- Amaro
- Andrea
- Andres Arica
- Bastian
- Belial
- Benja Bacaba
- Camilo
- Carlos
- Conny
- Dafne
- Dana
- Diego Serena
- Diego Vallenar
- Duvan
- Erin
- Jorge
- Juan
- Mario
- Maty Hermano
- Mauricio
- Millaray
- Nico
- Nikol
- Rafa
- Seba
- Sebas
- Tori
- Zack

> **Nota**: Algunos nombres tienen variantes (Diego Serena vs Diego Vallenar son personas distintas según documentación).

### Reglas de Exclusión Dinámica
- El protagonista (`selectedPlayerCharacterID`) y el ayudante activo (`selectedHelperCharacterID`) quedan excluidos del pool de clientes.
- Si el ayudante cambia durante la partida (ej. Alex -> Carlos), Carlos deja de ser cliente elegible y Alex vuelve automáticamente a ser un cliente elegible para visitar el restaurante.

## 2. Los Siete Comerciantes Oficiales (NPCs)

Estos 7 NPCs tienen establecimientos comerciales en la cuadra contigua al restaurante y poseen arcos narrativos completos con misiones específicas.

### NPC-ELENA — Verdulería Elena
**Establecimiento**: Verdulería (frutas y verduras)
**Trasfondo**: "Lo que alcanza para mañana"
- **Deseo externo**: Que el huerto y las ventas sobrevivan a las fluctuaciones de compra.
- **Conflicto interno**: Le cuesta pedir ayuda porque entiende el negocio como responsabilidad solitaria.
- **Arcos de Misión**:
  1. **Q_ELENA_01 — La caja justa**: Comprar cantidades pequeñas, evitar saturación de inventario, preparar receta con verduras.
  2. **Q_ELENA_02 — Antes de que se eche a perder**: Manejar entregas con vencimiento próximo, enseñar freshness y recetas alternativas.
  3. **Q_ELENA_03 — La lista compartida**: Planificar demanda para una once, Elena acepta coordinar compra mayor sin perder autonomía.
- **Relaciones Cruzadas**: Tomás recibe ingrediente de Elena para pan especial; completar ambas misiones muestra conversación corta.

### NPC-BRUNO — Carnicería Bruno
**Establecimiento**: Carnicería (cortes de carne)
**Trasfondo**: "La medida de la confianza"
- **Deseo externo**: Construir una clientela que respete calidad y seguridad alimentaria.
- **Contradicción**: Es exigente con los cortes, pero teme que esa exigencia suene poco amable.
- **Arcos de Misión**:
  1. **Q_BRUNO_01 — Corte y cuenta**: Consultar catálogo de carne, comprar con dinero suficiente, identificar receta compatible.
  2. **Q_BRUNO_02 — La cadena de frío**: Preparar, guardar o procesar carne sin romper regla de higiene.
  3. **Q_BRUNO_03 — El pedido difícil**: Durante almuerzo de mucha demanda, elegir entre receta costosa y otra con insumos disponibles.
- **Relaciones Cruzadas**: Elena y Bruno pueden proponer menú mixto sin conflicto destructivo.

### NPC-TOMÁS — Panadería Tomás
**Establecimiento**: Panadería (panes y masas)
**Trasfondo**: "El horno no espera"
- **Deseo externo**: Que el trabajo de madrugada sea visible y valorado.
- **Conflicto interno**: Se acostumbra a prometer entregas antes de calcular tiempos.
- **Arcos de Misión**:
  1. **Q_TOMAS_01 — La primera hornada**: Desbloquear y explicar lotes, tiempos y panes solo si Tomás vende pan/masa.
  2. **Q_TOMAS_02 — Una once con horario**: Integrar WorldClock con recomendación de menú.
  3. **Q_TOMAS_03 — Promesas anotadas**: Aprender a estimar cantidades con el jugador.
- **Relaciones Cruzadas**: Con Elena prepara evento de pan y verduras; con Bruno una once reforzada.

### NPC-MARINA — Pescadería Lucas
**Establecimiento**: Pescadería (pescados y mariscos)
**Trasfondo**: "El plato de otra casa"
- **Deseo externo**: Que su especialidad culinaria conserve identidad mientras dialoga con nuevas recetas.
- **Conflicto interno**: Le incomoda que una receta familiar se proclame universal.
- **Arcos de Misión**:
  1. **Q_MARINA_01 — Dos maneras correctas**: Comparar ingredientes opcionales y receta del catálogo.
  2. **Q_MARINA_02 — Preparar antes de prender**: Tutorial de preparado intermedio con orden correcto de procesamiento.
  3. **Q_MARINA_03 — La versión del barrio**: Menú temporal que conserva nombre de ficción y ficha real revisada.
- **Relaciones Cruzadas**: Aporta al cuaderno central una página sin nombres históricos inventados.

### NPC-AMELIA — Hotel Terral & Spa
**Establecimiento**: Hotel y Spa (alojamiento y servicios)
**Trasfondo**: "La fiesta que no sale perfecta"
- **Deseo externo**: Generar encuentros donde todos se sientan invitados.
- **Conflicto interno**: Intenta controlar demasiados detalles de cada evento.
- **Arcos de Misión**:
  1. **Q_AMELIA_01 — Listo el espacio**: Decorar mesa o sector sin bloquear rutas.
  2. **Q_AMELIA_02 — Se acabó el ingrediente**: Fiesta sufre cambio de menú, enseñar sustitución de receta permitida.
  3. **Q_AMELIA_03 — Que quede tiempo para conversar**: Terminar servicio y cerrar manualmente sin expulsar clientes.
- **Relaciones Cruzadas**: Conecta al cierre de capítulo 12.

### NPC-LUCAS — Quesería Sofía
**Establecimiento**: Quesería (quesos y lácteos)
**Trasfondo**: "Arreglar antes de agrandar"
- **Deseo externo**: Que muebles y herramientas duren.
- **Conflicto interno**: Admira lo nuevo, pero aprende a reparar primero.
- **Arcos de Misión**:
  1. **Q_LUCAS_01 — La mesa atravesada**: Mover mueble y comprobar paso a puerta, horno y mostrador.
  2. **Q_LUCAS_02 — Cada cosa a su escala**: Ordenar cocina según orientación front/back/side.
  3. **Q_LUCAS_03 — Una mejora con sentido**: Escoger entre comodidad y capacidad con efectos equivalentes.
- **Relaciones Cruzadas**: Bruno solicita instalación de frío; requiere verificar si estación existe antes de usarla.

### NPC-SOFIA — Especias y Condimentos
**Establecimiento**: Especias y Condimentos
**Trasfondo**: "La crítica que ayuda"
- **Deseo externo**: Fomentar un servicio coherente y justo.
- **Conflicto interno**: Su precisión puede sentirse fría para un restaurantero novato.
- **Arcos de Misión**:
  1. **Q_SOFIA_01 — El pedido no es un número**: Acertar mesa y persona destinataria, especialmente si dos pidieron la misma receta.
  2. **Q_SOFIA_02 — Un error recuperable**: Introducir pedido errado controlado en modo tutorial (alternativamente mostrar historia de error anterior).
  3. **Q_SOFIA_03 — Lo que se ve al final**: Recoger feedback después de cobrar, no premiar doblemente.
- **Relaciones Cruzadas**: Puede felicitar estrategia responsable de Bruno o arreglo accesible de Lucas según banderas.

## 3. Arco del Protagonista

### Identidad Elegida sin Biografía Impuesta
- El personaje seleccionado conserva su rostro, nombre y vestuario real.
- La historia nunca presume edad, origen, familia, salud, sexo o condición de la persona que inspiró una hoja de sprites.
- En vez de biografía fija, el jugador puede elegir una **actitud narrativa** al responder (no altera rendimiento):
  - `pragmatico`: Enfocado en soluciones prácticas y eficientes
  - `curioso`: Inclinado a aprender, preguntar y explorar
  - `acogedor`: Orientado hacia la comunidad, el cuidado y la hospitalidad
- Los mismos acontecimientos tienen textos variantes y ninguna opción es «mala».

### Escenas de Decisión Clave
1. **Primer plato fallido**: 
   - A: «Anoto qué pasó» (curiosidad)
   - B: «Repito con calma» (perseverancia) 
   - C: «Le pido un consejo» (comunidad)
2. **Primer cierre agotador**: Decidir si dedicar día siguiente a cocinar, ordenar o conversar.
3. **Restaurante reconocido**: Nombre del jugador y primeros muebles aparecen en galería de recuerdos.

## 4. Arco del Ayudante

### Amistad y Trabajo
- Todo Friend elegible puede ser ayudante, sin rol basado en supuestos personales.
- El juego genera rasgos mecánicos de ayudante por **arquetipo ficticio libre**:
  - `metodico`: Prefiere limpiar, ordenado, sistemático
  - `rapido`: Prioriza entrega rápida, eficiente en movimiento
  - `amable`: Acompaña nuevos clientes, sociable y comunicativo
- Antes de programar estos modificadores hay que aprobar equilibrio y persistencia; por ahora son solo variaciones de diálogo.
- El jugador puede cambiar de ayudante sin pérdidas ni resentimientos: el anterior vuelve al elenco disponible de comensales y nunca existe duplicado en escena.

### Microarcos del Ayudante
1. **Primera ayuda**: Aprendizaje de reserva de pedido.
2. **El ayudante falla una ruta**: Se replanifica sin teleportarse; comentario breve después del servicio.
3. **Reconocimiento opcional**: Retrato en tablero del personal, sin forzar relación romántica ni datos privados.

## 5. Arquetipos de Clientes y Estudiantes

### Arquetipos de Clientes (Ficción)
Los siguientes son arquetipos ficticios de NPC, no identificables con personas reales:
- Vecina habitual
- Turista
- Trabajador del comercio
- Visitante aficionado a recetas regionales
- Familia
- Crítico
- Cliente impaciente

Todos usan los mismos estados transaccionales de pedido y pago para evitar complejidad paralela.

### Estudiantes (Arquetipos Ficticios)
- Los estudiantes son **arquetipos ficticios de NPC**, no una simulación identificable de colegios ni estudiantes reales.
- Llegan a horas plausibles sin reproducir recorridos escolares reales.
- Pueden llegar solos o en grupos de 2–4, sujetos a capacidad, dinero y horario de juego.
- Compran colación/once según menú, tienen tolerancia moderada a espera.
- No consumen alcohol, pueden celebrar buena atención y se retiran normalmente al cerrar.
- En fechas festivas su aparición es una variante de demanda, nunca «misión escolar» obligatoria.

## 6. Estructura de Quest/Dialogo Preparada para Adaptación

Formato estándar para misiones narrativas:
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

## 7. Calidad Narrativa y Localización

### Principios de Diseño Narrativo
1. **Tres preguntas clave para cada escena**:
   - ¿Cambia algo observable?
   - ¿Suena a conversación chilena natural?
   - ¿Se puede omitir sin romper gameplay?

2. **Estándares de implementación**:
   - Probar texto a velocidad lenta y opción de saltar.
   - Ningún diálogo importante aparece sobre controles de estación activos.
   - Cada misión entrega progreso de un sistema existente o recompensa cosmética aprobada.
   - Nunca inventar eventos ocurridos en edificios reales.
   - Una narración «profunda» se logra con cambios y consecuencias comprensibles, no con giros fantásticos obligatorios.

3. **Referencias patrimoniales**:
   - Cualquier alusión a patrimonio real debe adjuntar referencia.
   - Indicar «ficción inspirada en Vicuña» cuando se mezclen elementos imaginados.
   - Nunca presentar como documental un puesto, domicilio, calle o comercio ficticio.

## 8. Criterios de Cierre de Campaña

Un capítulo se considera `DONE` solo si se cumplen todos estos criterios:
1. El disparador no se repite indebidamente.
2. Los flags se guardan y restauran correctamente.
3. La recompensa es idempotente (no se puede reclamar múltiples veces).
4. Los personajes y tiendas aparecen correctos en escena.
5. El diálogo se ve sin tapar el HUD.
6. No hay softlocks por stock o nivel.
7. Existe ruta de cancelación/reanudación.
8. Se aprobó el canon narrativo.
9. Hay captura/video de PlayMode como evidencia.
10. QA independiente lo repite en dispositivo físico.

El arco completo 1–12 se cierra mediante una prueba de campaña en partida nueva guardada a mitad.

## 9. Integración con Sistemas de Juego

### Conexión con Sistemas Existentes
- **Misiones**: Las historias se integran mediante `QuestSO` y `QuestManager`.
- **Reputación**: Las acciones narrativas afectan la reputación con comerciantes específicos.
- **Progresión**: Completar arcos narrativos otorga XP, desbloquea recetas o muebles exclusivos.
- **Economía**: Algunas misiones ofrecen descuentos o paquetes equivalentes en valor, nunca monedas premium.
- **Inventario**: Recompensas pueden incluir ingredientes, semillas o herramientas específicas del comerciante.

### Flujo de Trabajo Narrativo
1. **Descubrimiento**: El jugador interactúa con un comerciante y descubre su preocupación personal.
2. **Misión**: Se activa una cadena de misiones relacionadas con el oficio del comerciante.
3. **Desarrollo**: A través de múltiples interacciones, se revela el trasfondo y conflicto interno.
4. **Resolución**: El jugador ayuda al comerciante a superar su desafío mediante acciones relacionadas con el restaurante.
5. **Recompensa**: Se otorga una mejora tangible (descuento, conocimiento, objeto cosmético) y se desbloquea contenido futuro.
6. **Legado**: El comerciante recuerda la ayuda y ofrece diálogo mejorado en interacciones futuras.

## 10. Próximos Pasos para Implementación

### Fase de Canonización
1. Revisar y aprobar las propuestas narrativas en `10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md` y `02_BIBLIA_NARRATIVA_Y_MISIONES.md`.
2. Convertir propuestas NO canónicas a canon tras aprobación del propietario.
3. Implementar los sistemas de quest y diálogo basados en los contratos establecidos.
4. Crear los assets visuales necesarios para las escenas narrativas (galería de recuerdos, retratos, etc.).
5. Integrar con los sistemas de reputación, progresión y economía existentes.
6. Realizar pruebas de QA independiente en dispositivos móviles y PC.
7. Documentar todas las decisiones en el registro de decisiones (DEC files).

### Métricas de Éxito
- Retención de jugadores aumentada mediante conexión emocional con personajes.
- Comentarios positivos sobre la autenticidad del diálogo chileno.
- Logro equilibrado entre narrativa y gameplay (historia nunca bloquea sistemas core).
- Consistencia visual y narrativa entre todos los assets del juego.