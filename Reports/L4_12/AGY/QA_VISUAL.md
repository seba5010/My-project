[0m
> build · nemotron-3.5-super-vl-free
Aquí va la revisión visual QA de las 4 capturas, en español, lista, clasificada. Solo reporto lo que se ve; cuando no estoy seguro pongo DUDOSO.

**Imagen 1 — Cocina en juego**
- **GRAVE / DUDOSO:** Centro de la pasillo central hay una mesa de madera con tabla de cortar y cuchillo que no está claramente anclada a una pared; parece quedar en medio del área de tránsito. Si cae dentro de las filas centrales libres (`y=2,3,4`), viola R15 (pasillo central libre de 3 filas para la IA). No estoy 100 % seguro de si está pegada al muro trasero o flotando en el pasillo.
- **MENOR:** Arriba, borde superior del muro, aparecen respaldos de sillas de madera "flotando" por encima del nivel de la pared, sin suelo visible bajo sus patas.
- **DUDOSO:** Personaje quieto en el centro del pasillo central. Puede ser el jugador en tránsito (aceptable) o un NPC estático bloqueando el paso (problema de IA según R15).
- **DUDOSO:** Estación de lavado (izquierda superior) tiene un objeto pequeño blanco/rojo sobre la encimera que parece flotar sin soporte claro. Puede ser parte del sprite del mueble.

**Imagen 2 — Comedor**
- **MENOR:** Varias sillas alrededor de las mesas no están "pegadas" a la mesa ni mirando directamente hacia ella (están algo separadas y de perfil). Viola R4.6 (sillas pegadas mirando a la mesa, nada flotando).
- **MENOR:** Esquina inferior izquierda: un letrero aparece cortado por el borde de la imagen ("MER..."). Puede ser recorte de cámara o letrero de expansión mal posicionado.
- **DUDOSO:** Derecha, sobre una mesa/superficie, hay una caja de cartón. No tengo contexto claro si es decoración, basura o placeholder.

**Imagen 3 — Comedor (otro ángulo)**
- **MENOR:** Esquina inferior izquierda: letrero "MERCADO" cortado por el borde de la imagen.
- **DUDOSO:** Borde derecho: un elemento (¿letrero? ¿UI?) está cortado abruptamente por el marco.
- **MENOR:** Sillas en el borde inferior aparecen cortadas (solo se ven los respaldos), lo que sugiere bounds de cámara muy ajustados o muebles pegados al límite de pantalla.

**Imagen 4 — Vista mixta (comedor arriba, cocina abajo)**
- **GRAVE:** Lado derecho de la imagen se ven grandes áreas negras (fondo vacío exterior) junto al comedor y la cocina. Viola R9/R18: no debe haber fondos vacíos ni fachadas asomando dentro del recinto del restaurante; el exterior debe ser negro sólido sin huecos dentro de la huella.
- **GRAVE:** En la cocina (parte inferior), el suelo damero azul/blanco no cubre hasta el borde derecho; aparece negro vacío junto a la maceta. Viola R18: el piso interior debe cubrir toda la huella del restaurante.
- **DUDOSO:** La división horizontal entre comedor y cocina puede indicar bounds de cámara o escenas mal unidas; no sé si es intencional.
