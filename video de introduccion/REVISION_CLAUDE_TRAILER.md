# Revisión de Claude — Trailers v2 (2026-12-16 17:00)

Revisé cuadro por cuadro `Villa_del_Chef_Trailer_OFICIAL.mp4` (58.8 s) y `Villa_del_Chef_Trailer_EXTENDIDO_3MIN.mp4` (1:43) contra el original `videos de referencia/trailer.mp4`.
El original se ve nítido y saturado. Los v2 lo empeoran por 4 causas de la composición de HyperFrames, no del material.

## 1. Velo gris sobre el video (lo más grave)
Cerca de la mitad de los cuadros se ven lavados o grises: menú de personajes, vecinos, comercio, teléfono y recetas.
- Hay una capa oscura o de viñeta encima del video, o dos clips cruzados en fundido largo con opacidad parcial; se ven títulos fantasma superpuestos, por ejemplo "Villa del Chef" encima de "¿Podrás conquistar el Valle de Elqui?" en el EXT 0:04.
- Arreglo: el clip de juego debe ir a opacidad 1, sin capa encima. Fundidos de 6 a 8 cuadros como máximo, nunca superponer dos clips más de 0,25 s. Si se quiere viñeta, solo en los bordes y bajo el 15 %.

## 2. Subtítulos nuevos encima de los textos que ya trae el video
El trailer original ya trae sus propios rótulos abajo y al centro, quemados en la imagen. Los subtítulos cinéticos se ponen encima y se mezclan:
- EXT 0:12–0:16: "36 personajes únicos," sobre "Elige tu personaje 1/3".
- EXT 0:24–0:28: "inspirado en el patrimonio" y "sus comercios y los" sobre el rótulo del panel de vecinos.
- EXT 1:00: queda "Desbloquea mil **de nivel,** mplir objetivos.", ilegible.
- EXT 1:04: queda "La paciencia baja **frenar el caos en** ...", ilegible.
- OFICIAL 0:07: "Valle de Elqui," sobre "Elige tu personaje".
- OFICIAL 0:17: "una cocina y el" sobre "Dos mesas y una cocina".
- OFICIAL 0:40: "Y cuando cae la" sobre "Adelanto · El collar de Nico".
- Arreglo: subtítulos de la narradora **arriba** (franja superior, y≈8–12 %), o recortar o tapar el rótulo original con un zoom leve (scale 1.08 hacia arriba) para que no se vea. Nunca dos textos en la misma franja.

## 3. Insignias (badges) que tapan los títulos del video
La insignia de esquina superior izquierda ("ELIGE TU PERSONAJE", "CINCO ESTRELLAS", "AMANECER · MEDIODÍA · NOCHE"…) corta el título del video:
"uién va a cocinar hoy?", "omina el pan amasado", "ada jornada es distinta", "comerciantes de Vicuña".
- Arreglo: quitar la insignia cuando el clip ya trae un título propio, o moverla a la esquina inferior izquierda.

## 4. Subtítulos cortados a media frase
"Cada jornada en el", "misterios que esperan en", "Chef, gestiona desde tu": son bloques que terminan en preposición o artículo.
- Arreglo: en `subtitle_builder.py`, cortar los bloques solo en la puntuación o en pausas mayores a 250 ms de Whisper, con 2 a 5 palabras por bloque. No cerrar nunca un bloque en: de, en, el, la, los, las, y, tu, un, una, a.

## 5. Ritmo y referencias (sugerencia creativa)
Los 3 videos de referencia (trailers de juegos indie cozy) son casi todo **juego en movimiento**: personajes caminando, cocinando y clientes llegando, y pocas pantallas de menú.
El material de origen es en gran parte paneles de interfaz (menús, teléfono, milagros). Para acercarse a las referencias:
- Darle más tiempo a los clips con movimiento: calle de Vicuña, cocina a contrarreloj, horno, entrega con +$70, paseo en la ciudad. Ahí meter cortes rápidos al ritmo de `hora pico.mp3`.
- Comprimir los paneles de menú a 1–1,5 s cada uno, o mostrar 3 seguidos en un montaje rápido.
- Más adelante conviene grabar clips reales del juego en Unity: hora punta con muchos clientes, la noche en la plaza y el chef corriendo entre estaciones. Es lo que más acercaría el trailer a las referencias.

## Qué está bien y hay que mantener
- La voz femenina chilena (Catalina), Vicuña con V y la tarjeta final "VILLA DEL CHEF · PRÓXIMAMENTE".
- La intro con música sin voz y la entrada de `hora pico.mp3` desde 2:00 en la parte de la paciencia.
- Los cuadros que no tienen velo (horno, +$70, la calle con personajes) se ven excelentes: ese es el estándar.
