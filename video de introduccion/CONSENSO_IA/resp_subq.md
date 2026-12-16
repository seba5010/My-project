# Respuesta de SubQ Savant 1.4 Free (OpenCode) — Consenso del trailer de introducción

## 1. Estructura
Mantendría los 12 bloques (suman ~170 s + cierre: caben en 3 min), con tres cambios:
- **Empezar por el juego, no por la tarjeta.** 6–8 s de cocina llena, plato al mesón y "+$70" con la música sola; después entra la tarjeta "¿LISTO PARA COCINAR?" como pregunta.
- **Un bloque de crecimiento.** El brief dice "partes con 2 mesas y lo amplías": mostrar una mesa → comedor lleno en 2 s vende mejor la fantasía tycoon que cualquier menú.
- **Noche más compacta.** Los bloques 10 y 11 pueden fundirse en ~20 s y dejar espacio al collar de Nico como mini-historia con pregunta.

Sobra: paneles estáticos de más de 1–1,5 s. Falta: el payoff del ciclo día/noche y la progresión de mesas y maestría.

## 2. Narración
- **B2:** "Oye, chef… ¿quién se pone el delantal hoy? Acá hay treinta y seis pares de manos, y cada una con su historia."
- **B3:** "Bienvenido a tu pueblo, en pleno Valle del Elqui: calles de verdad, su plaza y su gente."
- **B4:** "Cada vecino guarda un ingrediente y un secreto. Y tú partes con dos mesas y una cocina… así empiezan todas las leyendas."
- **B5:** "¿Te falta leche? Sales, la compras donde Tomás y vuelves con el pan calentito. Aquí todo queda a la vuelta de la esquina."
- **B6:** "¡Se prende el horno! Coordina a tu equipo, saca los platos a tiempo… y corre, porque el hambre no espera a nadie."
- **B7:** "¿Se demoró? Repites. ¿Se quemó? Repites. Y cada estrella hace que tu receta cocine más rápido."
- **B8:** "¿Y cuando la fila ya no aguanta? ¡Tranqui! Manos Rápidas, Servicio Impecable, Tiempo Lento… ocho Milagros del Chef para dar vuelta el servicio."
- **B9:** "Y todo tu mundo cabe en el bolsillo: misiones, tienda, mapa… hasta tu Radio Elqui. Ah, y lo importante: las mejores recetas no se compran, se descubren."
- **B11:** "Cuando cae la noche, el pueblo cambia de cara. Nico anda buscando tres cristales… ¿lo ayudamos?"
- **B12:** "Tu cocina. Tu historia. Tu pueblo. ¡Nos vemos en Villa del Chef!"

Todas caben bajo los 14 s por bloque; las frases cortas dan respiro.

## 3. Voz
Una narradora, Catalina, de punta a punta: es la guía y la identidad del trailer. Lorenzo solo en micro-frases de personaje (sin estilos emocionales): en B10–B11, Nico dice "Le faltan tres cristales…" y Catalina responde. La energía la da el ritmo: frases cortas, `rate` entre -12 % y +13 %, pausas de 200–480 ms y pitch mínimo (±4 Hz) para no sonar robótica.

## 4. Versión de 1 min y TikTok de 25 s
**1 min (5 momentos):** (1) gancho: cocina llena y "+$70"; (2) elige personaje, 1 s; (3) tu pueblo y tus vecinos; (4) caos: horno, paciencia y un Milagro; (5) teléfono y receta secreta, 1 s; (6) noche, Nico y logo.
**TikTok 25 s:** 0–2 s gancho con la barra de paciencia casi vacía y el texto "¿AGUANTAS LA HORA PUNTA?"; 2–6 s "Tiempo Lento" (todo se congela menos el chef); 6–12 s montaje cocina/venta; 12–17 s "36 personajes"; 17–21 s "recetas secretas"; 21–25 s noche, logo y "Síguenos".
El gancho inicial: el plato cayendo con monedas y la barra al límite, nunca una tarjeta.

## 5. Música
De acuerdo con el mapa por actos. Ajustes: ambiente de día solo los primeros 6–8 s; capa de horda suave bajo la voz y al alza en los silencios; `hora pico` exactamente desde 2:00 en paciencia/Milagros; noche con ambiente tenso y campana lejana; cierre con hora pico. Ducking de -6 dB bajo la narración y 1 s de aire tras cada frase. Sumar SFX: whoosh en tarjetas, moneda al vender, chisporroteo y campana de pedido.

## 6. Top 3 de prioridades
1. **Material en movimiento:** grabar clips reales en Unity y cortar los menús a 1 s; es la diferencia que más se nota contra las referencias.
2. **Gancho y ritmo:** abrir con el mejor segundo y medio de juego y cortar en el golpe de la música.
3. **Legibilidad:** subtítulos de la narradora arriba, sin insignias cuando el clip ya trae título, fuente pixel y 3–5 palabras.

## 7. Viralidad
- **Frase gancho:** "Dos mesas, una cocina y todo un pueblo que quiere comer."
- **Momento memorable:** "Tiempo Lento": todo se detiene, la barra de paciencia se congela y el chef corre como loco; es un GIF que se comparte solo.
- **Pregunta al público:** "¿A quién pondrías a cocinar en tu restaurante?", mostrando los 36 personajes, invita a comentar.
- **Orgullo local:** "hecho en el Valle del Elqui" abre la conversación chilena y ayuda al boca a boca.
- **Cierre:** "Síguenos para la demo" y "agrégalo a tu lista de deseos".
