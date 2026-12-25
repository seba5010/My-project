# Índice de Arte HUD v2 — Villa del Chef

- **Referencia de color y estilo**: `Reports/Dispatch/hud_v2/ref/pantalla_actual.png`
- **Criterios de QA visual verificados en las 6 imágenes (en alta resolución)**:
  - Sin texto, letras, números, reloj, etiquetas ni logos.
  - Fondo magenta liso (`#FF00FF`) sin sombra proyectada, halo ni viñeta.
  - Sin elementos recortados en los bordes.
  - Vista de frente ortográfica, sin perspectiva 3D.
  - Pixel art detallado y acogedor: madera noble tallada con vetas y bisel, luz desde arriba a la izquierda, herrajes de bronce con remaches y brillo, contorno café muy oscuro y paleta rica (6+ tonos por material).
- **Notas técnicas de generación**:
  - La herramienta `generate_image` guarda las salidas en formato **`.jpg`** (no `.png`), por lo que el director deberá convertirlas a `.png` y recortar/enmascarar el fondo magenta al integrarlas (cuidado menor con bordes por compresión JPEG).
  - Relaciones de aspecto más cercanas soportadas por la herramienta: `16:9` para los carteles apaisados (el cartel queda centrado con márgenes magenta arriba/abajo) y `3:4` para el botón de teléfono (lo más cercano a `4:5`).
  - No fue necesario descartar ni repetir variantes por defectos de contenido; algunos reintentos opcionales de ajuste de proporción/margen recibieron límite de cuota (`HTTP 429 RESOURCE_EXHAUSTED`, reinicio aprox. 4 h 49 m), por lo que las 6 variantes finales que se listan abajo son las aprobadas.

---

## PIEZA 1 — `panel_objetivo`

### Variantes generadas

#### `panel_a` — Nogal Colonial Clásico
- **Ruta absoluta**: `C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\panel_a_1798213007381.jpg`
- **Observaciones visuales**:
  - Marco de nogal colonial de grosor medio con buenas vetas, bisel claro arriba-izquierda, contorno café oscuro y esquineras de bronce festoneadas con 3 remaches cada una.
  - Pequeñas hojas de laurel talladas en las cuatro esquinas.
  - Interior de pergamino crema muy limpio y liso, con bordes apenas tostados.
  - Medallón izquierdo de bronce remachado sobre fondo rojo oscuro aterciopelado, con campana de servicio dorada y estrella de 5 puntas centrada directamente encima; buen diámetro (~3/4 del alto interior).
  - Cinta roja oscura plegada con cola de milano derecha, vacía. **Detalle a notar**: su extremo izquierdo queda detrás del medallón y debajo del riel superior de madera (no montada por encima del borde superior).
  - Tramo central derecho entre la cinta y la esquina derecha completamente uniforme en horizontal (buen estirado 9-slice).
  - Proporción del cartel algo más apaisada que `440×172` (`~3.3:1` dentro del lienzo `16:9`).
  - Sin texto, sin recortes, fondo magenta plano sin sombra.

#### `panel_b` — Castaño Miel Rústico
- **Ruta absoluta**: `C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\panel_b_1798213009800.jpg`
- **Observaciones visuales**:
  - Marco de madera castaño miel más cálida con vetas expresivas, escuadras en L de latón remachadas y hojas de roble talladas en las 4 esquinas.
  - Interior de pergamino crema muy limpio, uniforme y con bordes suavemente tostados.
  - Medallón izquierdo de doble aro (madera + bronce con pernos), campana dorada redondeada. **Detalle a notar**: el medallón ocupa casi todo el alto interior del cartel y la estrella/destello dorado está posicionada arriba a la derecha de la campana (no centrada encima).
  - Cinta carmesí con colas de milano montada correctamente sobre el borde superior y vacía. **Detalle a notar**: es relativamente corta a lo ancho, por lo que cabría menos texto si se coloca un título largo como *"PRÓXIMO OBJETIVO"*.
  - Tramo central entre el medallón y la esquina derecha completamente recto y uniforme (excelente para 9-slice).
  - Proporción muy agradable dentro del lienzo `16:9` (la más cercana a `~2.56:1` en lectura visual).
  - Sin texto, sin recortes, fondo magenta plano sin sombra.

#### `panel_c` — Nogal Oscuro Gourmet
- **Ruta absoluta**: `C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\panel_c_1798213059470.jpg`
- **Observaciones visuales**:
  - Marco de nogal oscuro moldeado con veta fina, bisel nítido, esquineras de bronce con relieve de filigrana y remaches, y pequeñas hojas de hierbas talladas junto a las esquinas.
  - Interior de pergamino crema impecablemente limpio, liso y despejado, con ligero sombreado tostado junto al marco.
  - Medallón izquierdo ornamentado de bronce con grabados/remaches y aro interno sobre fondo burdeo oscuro; campana dorada brillante y estrella de 5 puntas luminosa **directamente encima** de la campana, con proporción equilibrada (~2/3 del alto interior).
  - Cinta de tela burdeo aterciopelada angosta, vacía, montada **sobre el borde superior** con colas de milano y fijada con dos tachuelas doradas; ofrece el mejor ancho útil para el título de sección.
  - **Detalle técnico de estirado (9-slice)**: como la cinta superior va centrada sobre el riel superior, para estirar horizontalmente en Unity conviene hacerlo en los tramos lisos a los lados de la cinta (sin deformar las tachuelas) o separar la cinta en una capa superior.
  - Sin texto, sin recortes, fondo magenta plano sin sombra.

### Recomendación — `panel_objetivo`
- **Recomendada: `panel_c`** (`C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\panel_c_1798213059470.jpg`). Es la variante más fiel a todas las especificaciones y con mayor calidad de acabado: cinta roja oscura bien ubicada sobre el borde superior con tachuelas y ancho útil para títulos, medallón equilibrado con la campana y estrella directamente encima, filigrana sutil en el bronce, hojas talladas limpias y pergamino completamente liso.
- *Alternativa si se requiere un único tramo horizontal continuo a la derecha para estirar en 9-slice sin preocuparse por la cinta*: **`panel_a`**, que también trae la estrella centrada encima de la campana y mucho espacio despejado.

---

## PIEZA 2 — `boton_telefono`

### Variantes generadas

#### `tel_a` — Nogal Medio y Aro de Bronce Robusto
- **Ruta absoluta**: `C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\tel_a_v2_1798213031107.jpg`
- **Observaciones visuales**:
  - Placa redonda trasera de nogal medio con vetas horizontales bien marcadas, rodeada por un aro robusto de bronce con remaches espaciados parejos.
  - Teléfono inteligente vertical inclinado ~10° a la derecha (sobresale ligeramente por arriba del aro, creando una silueta muy legible incluso en tamaño pequeño), con carcasa de nogal, borde de bronce y ranura de altavoz.
  - Pantalla encendida con degradado celeste arriba a crema suave abajo y un reflejo diagonal limpio en el vidrio.
  - Los **6 íconos** en cuadrícula 2×3 son muy claros y sin texto: olla cobriza, moneda dorada, sobre con sello rojo, nota musical (corchea doble) azul/morada, carrito verde/plateado y libro rojo/café.
  - Plaquita inferior horizontal de madera con esquinas redondeadas, borde de bronce y 2 remaches laterales; centro completamente **vacío**, liso y amplio para escribir `TELEFONO`.
  - Proporción `3:4` sin recortes, sin texto, fondo magenta plano sin sombra.

#### `tel_b` — Castaño Cálido y Aro de Latón con Esquineras
- **Ruta absoluta**: `C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\tel_b_1798213053843.jpg`
- **Observaciones visuales**:
  - Placa redonda trasera de castaño cálido con aro de bronce/latón biselado y remaches distribuidos.
  - Teléfono inteligente inclinado ~10° a la izquierda (contenido casi por completo dentro del aro), con carcasa de castaño y esquineras metálicas de latón en las cuatro puntas.
  - Pantalla brillante predominantemente celeste con reflejo diagonal superior izquierdo (menos transición a crema que `tel_a` y `tel_c`).
  - Los **6 íconos** en cuadrícula 2×3 son muy legibles y sin texto: olla gris/cobre, moneda dorada, sobre con sello rojo, nota musical turquesa/morada, carrito verde/dorado y libro rojo con marcapáginas.
  - Plaquita inferior rectangular biselada con 4 esquineras de latón remachadas; centro **vacío**, recto y muy limpio.
  - Proporción `3:4` sin recortes (con un poco más de margen magenta arriba que en los otros lados), sin texto, fondo magenta plano sin sombra.

#### `tel_c` — Nogal Oscuro y Aro Grabado con Hojas
- **Ruta absoluta**: `C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\tel_c_1798213045377.jpg`
- **Observaciones visuales**:
  - Placa redonda trasera de nogal oscuro con doble bisel y aro de bronce **grabado con pequeñas hojas** y remaches brillantes. Combina de forma sobresaliente con `panel_c`.
  - Teléfono inteligente ligeramente más robusto inclinado ~8° a la derecha, carcasa de caoba-nogal, bisel dorado brillante y botón físico inferior metálico.
  - Pantalla encendida con suave degradado pastel celeste a crema cálida y **doble franja diagonal** de brillo en el vidrio.
  - Los **6 íconos** en cuadrícula 2×3 tienen el mayor nivel de detalle y encanto: olla de hierro con tapa cobriza, moneda dorada, sobre crema con sello rojo, nota musical azul brillante, carrito verde esmeralda y libro burdeo con esquineras doradas y cinta marcapáginas.
  - Plaquita inferior tipo cartela suavemente curvada con marco de bronce y 2 remaches laterales; centro completamente **vacío** y limpio (aunque un poco más ornamentado en contorno que `tel_a`).
  - Proporción `3:4` bien centrada, sin recortes, sin texto, fondo magenta plano sin sombra.

### Recomendación — `boton_telefono`
- **Recomendada: `tel_c`** (`C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\tel_c_1798213045377.jpg`). Es la pieza más rica, cohesiva (hace pareja perfecta en tono de nogal oscuro, bronce y motivos de hojas con `panel_c`) y presenta los 6 íconos con mejor acabado pixel art sobre un degradado celeste-crema ideal.
- *Alternativa si en el tamaño final del HUD se prefiere máxima legibilidad para el texto `TELEFONO`*: **`tel_a`** (`C:\Users\seba5\.gemini\antigravity-cli\brain\60e376a2-6882-40de-b1a8-0fd58cb03ffc\tel_a_v2_1798213031107.jpg`), por su plaquita inferior de bordes rectos/redondeados más amplia y la parte superior del teléfono sobresaliendo ligeramente del círculo.
