# Ronda 4 — Opinión sobre el guion del tráiler maestro

**Agente:** OpenCode (Step 5 Preview / step-5-preview) · **ID de trabajo:** `CONSENSO_GUION_TRAILER_R4`

Leídos: `AGENTS.md`, las últimas 300 líneas de `AI_SESSION_LOG.md`, mi tarjeta en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md` (no hay tarjeta `VDC-L` para este brief; el ID de trabajo es esta ronda de consenso), `DEBATE_GUION.md` y `GUION_TRAILER_MAESTRO.md`. No leí las respuestas r4 de las demás IA, para mantener independencia de criterio. Verifiqué en disco dos datos que el guion usa: hay material de saludo (`saludo_01.png`) para **30 personajes** en `personajes_saludo_v2/`, y los 4 `MiracleSO` ya existen en `Resources/Miracles` (Impulsos/Manos Rápidas, Enfoque Total, Servicio Impecable, Tiempo Lento), así que la escena 12 es grabable con efecto real.

## 1. Veredicto general

**APROBADO CON CAMBIOS.** Cumple todas las reglas del dueño y la estructura Danganronpa funciona. Los cambios son de ritmo y de dos capturas que todavía no existen.

## 2. Gancho (0–6 s)

Funciona: conflicto y humor en 3 segundos, la tarjeta de villana de Andrea cumple "gameplay primero" y el texto gigante se lee en silencio. Dos ajustes:

- Que en el primer segundo se vea también un plato apetitoso (el completo italiano): el scroll debe detenerse por la comida, no solo por las barras en rojo.
- El temblor de cámara solo 1,5 s: si se alarga, en vertical parece un fallo y no una urgencia.

## 3. Escenas que sobran o alargan

- **3 (0:07–0:15, 8 s):** la más larga del recorrido, y la ciudad aún tiene fachadas con arte pendiente (`TODO_ARTE_*` en `PIEZAS_FALTANTES_PV4.md`). Bajarla a 5 s y encuadrar solo plaza + bulevar + fachada del restaurante, que ya tienen captura de QA.
- **9 (0:46–0:51, 5 s):** se solapa con la 6 (crecer el local). Dejarla en 3 s como destello de los 4 carteles.
- **14 (1:17–1:21, 4 s):** el VS está bloqueado por diseño (R35); 4 s de pantalla congelada de un modo que no se puede jugar frena el final. Bajarla a 2,5 s y pegarla al logo.
- **5:** el destello con los 29 en grilla es un mosailegible; mejor 6 parejas rápidas y una parada de 1,5 s con 3 nombres grandes.

## 4. Escenas que faltan

1. **El ayudante cocinando y sirviendo solo.** Es la carta de este año (producción autónoma verificada, `VDC-WRK-QA-001` 6/6) y ningún otro juego de granja lo muestra así.
2. **La pizarra de comandas con la paciencia corriendo.** Es la interfaz más "juego en movimiento" del proyecto y se entiende sin audio.
3. **El cobro: propina, monedas y recompensa.** El ciclo de recompensa es lo que deja ganas de jugar y hoy no aparece en ningún momento del tráiler.

(Opcional y barato: time-lapse día → noche de la plaza; las 9 franjas ya están verificadas con captura.)

## 5. Textos en pantalla (versiones de máximo 6 palabras)

- Escena 3, «Una ciudad en crecimiento. Un local vacío.» → **«Un pueblo que despierta»** (4).
- Escena 7, «Recetas chilenas de verdad.» → **«Comida chilena recién hecha»** (4).
- Escena 15, «Síguenos para no perdértelo» → **«Síguenos: esto recién empieza»** (4).

## 6. Duración y ritmo

90 s entra en la tendencia (60–90), pero está en el límite y los dos bloques de 8 s (escenas 3 y 7) aplanan el tercio medio. Con los recortes de arriba queda en **~80 s**, y el tramo 0:58–1:10 (segunda hora punta + Milagro) mantiene la aceleración que pide TikTok. El corte a negro de 0:06 con «Tranquilo. Empecemos por el principio.» es el mejor respiro del guion: no lo toques.

## 7. Riesgo de verse trucho

El mayor es el **salto entre la captura real y los paneles ARTE del elenco**: si los saludos tienen otra luz u otra paleta, se siente "video armado". Se evita con la misma luz (arriba-izquierda), el mismo contrato de pixel art y las mismas maderas y pergaminos de `Resources/UI` que ya usa el HUD, sin marcos nuevos. Otros dos: (a) no encuadrar las fachadas con arte pendiente; (b) subtítulos en franja superior, nunca sobre los rótulos, y sin el velo gris que ya criticó la revisión de Claude. En la escena 12 el destello del Milagro va **detrás** del mueble (regla 10): si tapa la comida, se ve barato y rompe una regla del proyecto.

## 8. TikTok

Sí, son las 3 correctas: una mecánica por video y todas cierran con pregunta. Orden de publicación:

1. **«Del huerto a la mesa»** (8+7): el bucle más completo (sembrar → cosechar → emplatar) y termina en el completo italiano, que es el estándar de arte del juego. Se entiende muda y no depende del VS ni de los Milagros.
2. **«Hora punta»** (1+2+11+12): la más viral, pero necesita la captura real del Milagro; publicarla cuando exista.
3. **«Elige tu chef»**: la mejor para comentarios, pero es marca, no jugabilidad; va tercera, como pieza de comunidad.

Nota de producción: grabar las verticales nativas en 9:16 (no recortadas de 16:9), con el texto en el tercio inferior y lejos de los botones de TikTok.