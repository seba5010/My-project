# BRIEF — Tráiler de Villa del Chef con REFERENCIA MAESTRA (ronda 2 de consenso)

**Pedido del dueño:** "ocupa este como referencia maestra para que me hagas un tráiler de mi juego y llega a un consenso con todas las IA".
Participan: Codex, Antigravity, DeepSeek/SubQ (opencode), Kimi, Step, MiniMax, Nemotron Lightning y Nemotron Super VL. Claude integra.

## 1. La referencia maestra (analizada por Claude, cuadro a cuadro)
Tráiler oficial de un juego 2D de novela visual + misterio (Danganronpa: Trigger Happy Havoc, IGN, 1:48). Arte 2D estático que se siente MUY dinámico.

| Tiempo | Qué pasa |
|---|---|
| 0:00–0:10 | Logos y clasificación, sin audio |
| 0:10–0:25 | Ambiente del lugar: tomas cortas y misteriosas (rejas, carteles, cámaras, un televisor) |
| 0:25 | GOLPE DE LOGO sobre rojo |
| 0:27–0:33 | Presentación del protagonista (fondo con anillos concéntricos) |
| 0:33–0:48 | DESFILE DEL ELENCO: paneles DIAGONALES de color fuerte, 2 personajes por pantalla, NOMBRE en tipografía grande que entra animada. Silueta → revelación |
| 0:45–0:50 | Siluetas y glitch (suspenso) |
| 0:50–0:56 | Tarjeta del "villano/mascota" con su nombre en franja roja |
| 0:56–1:12 | Resto del elenco, más rápido; la mascota golpea la pantalla |
| 1:12–1:20 | Juego real con interfaz (pantalla de día) |
| 1:19 | GOLPE DE TEXTO GIGANTE que anuncia la mecánica central ("ALL RISE / CLASS TRIAL") |
| 1:20–1:32 | Mecánica central con interfaz real, cortes muy rápidos |
| 1:32–1:35 | Otra palabra gigante (HOPE), animada |
| 1:35–1:42 | Tensión: mascota, primer plano de ojo con espiral |
| 1:42–1:48 | Arte con todo el elenco + logo + fecha + lema corto ("Pull the Trigger!") |

Datos medidos: 58 cortes en 108 s (toma media 1,9 s), acelera: 14 / 18 / 26 cortes por tercio. SIN narrador: todo lo cuenta la música, los textos golpe y los nombres.

## 2. Nuestro material
- Tráiler fuente del juego (`video de introduccion/videos de referencia/trailer.mp4`, 3:15): pueblo, calles con personajes, plaza, selección de chef (36), ayudante, dos mesas, compras al vecino, cocina, horno, estrellas de maestría, cliente enojado + paciencia, Milagros del Chef (Manos Rápidas, Servicio Impecable, Tiempo Lento), teléfono (misiones, tienda, Radio Elqui, recetario), recetas secretas, noche, Nico y su collar de 3 cristales, elenco final.
- NUEVO: animaciones de SALUDO de cuerpo completo (estilo retrato de referencia, no chibi) de los personajes del elenco (Codex las está haciendo; piloto aprobado: Seba y Nico). Sirven para el desfile de elenco.
- Motor propio: HyperFrames (HTML+GSAP) + cortes con Whisper + voces Edge (Catalina y Lorenzo, es-CL) + SFX sintetizados + subtítulos. Render con GPU.
- Intro de 1 min ya aprobada en parte (`terminado/Villa_del_Chef_Intro_1MIN.mp4`).

## 3. Reglas del dueño (no negociables)
- NUNCA nombrar "Vicuña" en voz ni texto: decir "el pueblo" / "tu pueblo".
- Máximo 3 minutos. Que genere tendencia y ganas de jugar. Juego EN DESARROLLO (no fecha; "Próximamente").
- Música: al dueño le GUSTÓ la parte del cliente enojado con "hora pico"; para el resto prefiere algo tranquilo estilo lofi ("sonido de fondo de noche"). La canción "hora pico" completa le parece muy movida.
- Tomar las IDEAS de la referencia (paneles diagonales, nombres grandes, textos golpe, ritmo que acelera), NO copiar su estética exacta (anillos/dianas, tipografía, Monokuma). Identidad propia: pixel art chileno cálido (rojo, dorado, verde azulado, crema).
- Nada de marcas reales. No inventar personalidades de personas reales: los nombres del elenco sí se pueden mostrar.

## 4. Responde en español, en este orden, máximo 700 palabras
1. **Duración y estructura**: propone la línea de tiempo segundo a segundo (bloques) adaptando la referencia maestra a Villa del Chef.
2. **¿Narrador sí o no?** La referencia no tiene. Nosotros teníamos a Catalina. Decide: sin voz, voz mínima (3–5 frases), o voz completa. Justifica.
3. **Desfile del elenco**: cómo presentar a ~30 personajes con sus saludos (cuántos por panel, duración, orden, quién es protagonista, quién es el "villano" — propuesta: el CLIENTE HAMBRIENTO / ENOJADO como antagonista cómico).
4. **Textos golpe**: lista las palabras gigantes (máx. 3 palabras cada una) y en qué segundo van (ej.: "¡HORA PUNTA!", "¡TRANQUI!", ...).
5. **Música**: cómo combinar lofi tranquilo + el tramo de "hora pico" sin que sea muy movido.
6. **Versión TikTok vertical (≤30 s)** derivada.
7. **Una idea para que sea viral** (comentarios, compartir).
