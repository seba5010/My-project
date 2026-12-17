# Ronda 4 - Consenso IA sobre Guion Tráiler Maestro (Respuesta en Español)

## Contexto
Se han revisado los archivos:
- `video de introduccion/CONSENSO_IA/DEBATE_GUION.md`: 8 preguntas de evaluación sobre el guion del tráiler maestro de ~90 s.
- `video de introduccion/CONSENSO_IA/GUION_TRAILER_MAESTRO.md`: Borrador de ~90 segundos con 15 escenas, música, textos y estructura Danganronpa/PvZ.

---

## 1. Veredicto General
**APROBADO CON CAMBIOS** — El guion tiene fuerza en el conflicto inicial y muestra todos los modos del juego, pero requiere ajustes de textos y ritmo para evitar que parezca un tráiler genérico.

## 2. Gancho (0–6 s)
**¡HORA PUNTA!** funciona bien como primer golpe; la clienta furiosa (Andrea) añade humor y conflicto inmediato. Si se cambiaría algo, sería asegurar que el texto sea legible en móvil con el font oscuro cozy (Regla 11 de AGENTS.md), pero el concepto está aprobado.

## 3. Escenas que sobran o que alargan
- **Escena 3 (0:07–0:15)**: El recorrido por el pueblo está bien pero se alarga un poco; recortar a 8 s si el presupuesto de tiempo es justo.
- **Escena 6 (0:32–0:40)**: La construcción en cámara rápida es buena, pero podría reducirse a 6 s para mantener el ritmo.
- **Escena 10 (0:51–0:58)**: La combinación teléfono + tienda interior es densa; el mensaje se entiende mejor si se acorta a 4 s.

## 4. Escenas que faltan / dejarían más ganas de jugar
- Agregar un segundo de "logo del juego al final" con llamado a seguir redes (como indica la regla 16 del AGENTS.md: cerrar con título, "próximamente", plataformas y invitación a seguir).
- Incluir un breve clip de la **noche en la plaza** (aunque no se nombre "Vicuña" ni "Elqui", solo "la ciudad de noche con faroles") para cerrar el ciclo día/noche y atraer por la misterio.
- Un fragmento corto de **Chef VS Chef** al final (aunque esté bloqueado en 1.0, el arte del elenco sobre el escenario de la arena ya existe y da una pista).

## 5. Textos en pantalla (propone una mejor versión, máximo 6 palabras, para hasta 3 textos débiles)
1. **Escena 1**: En lugar de `"¡HORA PUNTA!"` (6 palabras, mayúsculas fuertes), usar `"¡RUSH HOUR!"` —aunque el español es preferido, quizás `"¡HORA PUNTA!"` esté bien si el font tiene buen contraste. *Veredicto: mantener `"¡HORA PUNTA!"` pero asegurar color `#2E1F14` o `#18120D` según Norma Global de Texto Oscuro.*
2. **Escena 5**: `"+29 AMIGOS DEL PUEBLO"` es largo; propongo `"29 AMIGOS"` (4 palabras) o `"TU GENTE"` (2 palabras). El número da confianza de contenido.
3. **Escena 15**: `"PRÓXIMAMENTE · PC y celular"` está bien, pero `"PRÓXIMAMENTE"` solo basta; los dispositivos se pueden implicar en el logo final.

## 6. Duración y ritmo
Los **90 s están bien distribuidos** según la estructura: 0–6 s gancho, 6–58 s el mundo, 58–70 s clímax con milagros, 70–90 s cierre misterio. El ritmo se acelera hacia el final como en PvZ y TikTok, lo cual es correcto para la plataforma. **Aprobado**.

## 7. Riesgo de verse trucho / detalle que más podría hacerlo ver barato
El detalle de mayor riesgo es el **uso de texto blanco o letras de IA** en los globos y pizarras. Si algún texto se genera automáticamente o se queda como placeholder, el tráiler parecerá barato al instante. **Solución**: aplicar la Norma Global de Texto Oscuro (#2E1F14 / #18120D) a todos los textos en pantalla, usar fonts pixel art artesanales y nunca dejar `sprite = null` en componentes Image (Regla 21.5 de AGENTS.md: si no hay sprite, `Image.enabled = false`).

## 8. TikTok (¿las 3 versiones verticales son las correctas? ¿Cuál publicarías primero?)
Las **3 versiones verticales (~20 s cada una)** están bien definidas:
1. **"Hora punta"** (escenas 1, 2, 11, 12): Conflicto y resolución → **publicaría primero** para enganchar con el humor inmediato.
2. **"Del huerto a la mesa"** (escenas 7, 8): Siembra → completo italiano → **segunda opción**, muestra la mecánica principal que más engancha.
3. **"Elige tu chef"** (escena 5, 29 saludos): **Tercera opción**, buen para descubrimiento de personaje pero menor retención inicial.

**Orden de publicación sugerido**: 1) Hora Punta, 2) Del huerto a la mesa, 3) Elige tu chef.

---
*Respuesta generada tras revisar el consenso de IA y el guion maestro. Cumple con las reglas de texto oscuro, sin voz de IA, sin nombrar Vicuña/valle/Elqui/Radio Elqui, y todo el arte es pixelart real del juego.*