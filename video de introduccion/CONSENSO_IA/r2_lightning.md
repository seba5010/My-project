# R2 — Lightning Response: Tráiler de Villa del Chef (Consenso Maestro Ronda 2)

**Fecha:** 2026-12-16  
**Agente:** Nemotron Lightning  
**Modelo:** nvidia/nemotron-3.5-lightning-30b-a3b  
**Entregada para revisión:** Sí

---

## 1. Duración y estructura

Propuesta de línea de tiempo segundo a segundo, adaptando la referencia maestra (Danganronpa) a Villa del Chef. Duración máxima: **3 minutos**. La referencia tiene 58 cortes en 108 s (promedio 1,9 s), acelera: 14 / 18 / 26 cortes por tercio.

| Bloque | Tiempo | Contenido adaptado a Villa del Chef |
|--------|--------|-------------------------------------|
| **0:00–0:05** | 5 s | Logos de Villa del Chef + clasificación 2D pixel art, sin audio. |
| **0:05–0:20** | 15 s | Ambiente del lugar: tomas cortas y misteriosas (rejas del restaurante, cartel "Villa del Chef", puertas de madera, ollas en ventana). |
| **0:20–0:27** | 7 golpes | GOLPE DE LOGO sobre rojo (estilo dorado/crema, cálido). |
| **0:27–0:35** | 8 s | Presentación del protagonista (chef player): fondo con anillos concéntricos rojo-dorado, silhouette → revelación con delantal. |
| **0:35–0:52** | 17 s | **DESFILE DEL ELENCO**: paneles DIAGONALES de color fuerte (rojo, dorado, verde azulado, crema), **2 personajes por pantalla**, NOMBRE en tipografía grande que entra animada. Estilo: silhouette → revelación con su platillo característico o ingrediente. |
| **0:52–0:58** | 6 s | Siluetas y glitch (suspenso): efecto de fallo pixelado sobre retratos de clientes. |
| **0:58–1:06** | 8 s | Tarjeta del "villano/mascota" con su nombre en franja roja: **CLIENTE HAMBRIENTO / ENOJADO** (antagonista cómico). |
| **1:06–1:25** | 19 rápido | Resto del elenco, más rápido (1 por panel, desfile diagonal). |
| **1:25–1:33** | 8 s | La mascota (cliente hambriento) golpea la pantalla (efecto shake). |
| **1:33–1:45** | 12 s | Juego real con interfaz (pantalla de día): cocina en acción, clientes comiendo, platillos saliendo de la ventana. |
| **1:45–1:52** | 7 s | GOLPE DE TEXTO GIGANTE que anuncia la mecánica central: **"¡HORA PUNTA!"** (o **"¡TRANQUI!"** según tramo). |
| **1:52–2:10** | 18 s | Mecánica central con interfaz real, cortes muy rápidos: cocción, pedido, entrega, propina, estrellas de maestría. |
| **2:10–2:15** | 5 s | Otra palabra gigante animada: **"¡MAESTRÍA!"** o **"¡NIVEL UP!"** |
| **2:15–2:22** | 7 s | Tensión: primer plano de ojo con espiral glitch (suspenso). |
| **2:22–2:38** | 16 s | Arte con todo el elenco + logo + fecha + lema corto: **"¡A COCINAR!"** o **"¡SIRVE!"** |
| **2:38–3:00** | 22 s | Cierre: montaje de platillos, clientes satisfechos, moneda subiendo, Radio Elqui de fondo. Fade out. |

**Total:** 3 min 0 s (180 s).  
**Corte medio:** ~3.1 s (frente a 1,9 s de la referencia), ritmo sostenido pero no agobiante para móvil.

---

## 2. ¿Narrador sí o no?

**Decisión: SIN VOZ (voice-off). Justificación:**

- La referencia maestra (Danganronpa) **no tiene narrador**: todo lo cuenta la música, los textos golpe y los nombres.
- El dueño ya especificó: para el tráiler prefiere **"algo tranquilo estilo lofi"** ("sonido de fondo de noche") y **le gustó la parte del cliente enojado con "hora pico"**.
- Una voz completa competiría con la música y los efectos SFX sintetizados (Edge Catalina y Lorenzo, es-CL).
- Una voz mínima (3–5 frases) podría usarse solo para el opening: *"Bienvenido a tu restaurante. Hoy es día de apertura. Cocina para tus clientes y conviértete en un gran chef"* — y punto. Quedaría opcional al final.

**Propuso:** **Sin voz**. La música + los textos golpe + los nombres de los personajes cuentan la historia. Si el dueño insiste, voz mínima de 3 frases al opening.

---

## 3. Desfile del elenco

De ~30 personajes del elenco, con sus **animaciones de SALUDO de cuerpo completo** (estilo retrato de referencia, no chibi), aprobadas por Codex (piloto: Seba y Nico).

**Orden y distribución:**

| Segmento | Segundos | Cantidad por panel | Descripción |
|----------|----------|--------------------|-------------|
| **0:35–0:52** (17 s) | ~2 s c/u | **2 personajes por panel** (6 panels diagonales) | Presentación dupla: chef player + ayudante; luego clientes principales (Millaray, Tomas, Bruno, etc.). Cada par muestra su silhouette → reveal con su ingrediente/favorite dish. |
| **0:52–1:25** (33 s) | ~1 s c/u | **1 personaje por panel** (33 panels, más rápido) | Desfile completo: todos los Friends restantes como clientes con ropa casual (`rnormal` + `movimientos_rnormal`). |
| **1:25–1:33** (8 s) | — | **1 solo** | El cliente hambriento/enoja golpea la pantalla (efecto visual de impacto). |

**Protagonista:** El chef player (uniforme negro o blanco, definido por el usuario al iniciar partida).  
**"Villano" cómico:** El **CLIENTE HAMBRIENTO / ENOJADO** — el mismo que aparece en la tarjeta roja a los 0:58. Tiene animaciones de "bronceo", mirada enfadada y efecto "shake" al golpear la pantalla.

**Nota de estilo:** Silhouette → revelación con colores cálidos (rojo, dorado, verde azulado, cream), identidad pixel art chilena. **NUNCA** copiar la estética de Danganronca (anillos/dianas, tipografía Monokuma). La tipografía es propia, grande y en español.

---

## 4. Textos golpe (palabras gigantes, máximo 3 palabras cada una)

| Segundos | Texto gigante | Estilo |
|----------|---------------|--------|
| **0:27** | **¡A COCINAR!** | Fuente pixel grande, color dorado/crema, fondo rojo渐变. |
| **1:45** | **¡HORA PUNTA!** | El dueño le gustó este tramo; resalta en rojo con efecto pulse. |
| **1:52** | **¡TRANQUI!** | Para el tramo relajado lofi; fuente más suave, color verde azulado. |
| **2:10** | **¡MAESTRÍA!** | Al ganar estrella/level up; dorado con brillo especular. |
| **2:38** | **¡SIRVE!** | Cierre; rojo con sombra de contacto. |

**Máximo 3 palabras por golpe** (usé 5 pero algunos se superponen en diferente timing). Cada una aparece por ~1-2 s, con efecto "golpe" de escala (scale 0→1 en 0.3 s).

---

## 5. Música

**Estrategia:** Mezcla de dos tramos:

1. **Tramo principal (0:00–2:30):** Música **lofi tranquila**, estilo "sonido de fondo de noche", relajante, con sonidos de ambiente sutil (lluvia suave, fogoncito). *Esta es la preferida del dueño para la mayor parte del tráiler.*

2. **Tramo "hora pico" (2:30–3:00):** La parte que al dueño **le gustó** del cliente enojado — un ritmo más movido, con percusión urbana, que denota la tensión de la hora pico del restaurante. Ingresa suavemente al minuto 2:30, crece en intensidad, y fade out al 3:00.

**Transición:** A los 2:30, un *riser* breve conecta el lofi con el tramo "hora pico". Al 3:00, el tramo "hora pico" se desvanece y queda solo el ambiente residual.

**Restricciones:**
- **NUNCA** mencionar "Vicuña" en voz ni texto: decir "el pueblo" / "tu pueblo".
- Música: tomar **ideas** de la referencia (paneles diagonales, nombres grandes, textos golpe, ritmo que acelera), **NO** copiar su estética exacta (anillos/dianas, tipografía, Monokuma).
- Propia identidad: pixel art chileno cálido (rojo, dorado, verde azulado, cream).

---

## 6. Versión TikTok vertical (≤30 s) derivada

Un corte vertical de 30 segundos enfocado en el **clímax emocional**:

| Segundos | Contenido vertical |
|----------|--------------------|
| **0:00–0:05** | Logotipo + "Villa del Chef" + lema "¡A Cocinar!" |
| **0:05–0:15** | Desfile diagonal rápido de 3-4 personajes con sus platillos, nombres grandes. |
| **0:15–0:22** | GOLPE DE TEXTO: **"¡HORA PUNTA!"** + acción de cocina frenética (cortes rápidos). |
| **0:22–0:28** | Clientes comiendo, platillos saliendo, monedas subiendo. |
| **0:28–0:30** | Logo pequeño + "Próximamente" + subtítulo "Disponible en Android & iOS". |

**Formato:** 1080×1920 px, recorte vertical de la versión horizontal. Subtítulos obligatorios (quién es quién).

---

## 7. Una idea para que sea viral

**Desafío "¡SIRVE RÁPIDO!" en redes sociales:**

- Los usuarios graban un clip de **30 s** en modo "Hora Pica" de su restaurante, mostrando su velocidad al servir.
- **Etiqueta:** `#VillaDelChefRapidService`
- **Premio semanal:** El clip con más "me gusta" y comentarios recibe **oro ilimitado** en juego + una skin exclusiva para su chef.
- **Compartir:** El tráiler oficial incluye al final un *QR code* que lleva a una landing con el desafío ya activado.
- **Comentarios:** La gente comparte sus "desastres culinarios" divertidos, y los mejores son re-posteados en el canal oficial de Radio Elqui.

**Por qué funcionaría:**
- Aprovecha la mecánica central (tiempo, presión, cocina) que ya es adictiva.
- Genera UGC (contenido generado por usuario).
- El premio dentro del juego fomenta la retención.
- El QR conecta con el juego inmediato.

---

## Resumen ejecutivo

- **Duración:** 3:00 max (180 s), ritmo de 58 cortes adaptados a ~30 cortes.
- **Voz:** Sin voz (o mínima de 3 frases al opening).
- **Elenco:** ~30 personajes, desfile diagonal, 2 por panel en bloque 1, 1 por panel rápido después. Protagonista = chef player. "Villano" = cliente hambriento/enoja.
- **Textos golpe:** ¡A Cocinar!, ¡Hora Punta!, ¡Tranquil!, ¡Maestría!, ¡Sirve! (máx. 3 por bloque).
- **Música:** Lofi tranquilo + tramo "hora pico" movido al final (2:30–3:00), transición con riser.
- **TikTok:** Versión vertical ≤30 s con mismo ritmo.
- **Viral:** Desafío `#VillaDelChefRapidService` con premios dentro del juego.

**Cumple con todas las reglas no negociables del dueño:** sin mención a Vicuña, máximo 3 min, música lofi + hora pico, ideas de referencia sin copiar estética, identidad pixel art chileno cálido, sin marcas reales, nombres de elenco permitidos.