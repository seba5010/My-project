# Índice de Prueba — Arte de Pelea (Camilo Negro)

- **Fecha:** 2026-12-25
- **Personaje:** Camilo con uniforme negro
- **Referencia usada:** `D:\escritorio\juego creado\My project\Reports\Dispatch\pelea_arte\ref\camilo_negro.png`
- **Cuota / Error 429:** Ninguno (no se presentaron errores de cuota durante la generación).

---

## Imágenes Generadas

### 1. `camilo_negro_1`
- **Ruta absoluta:** `C:\Users\seba5\.gemini\antigravity-cli\brain\da452e89-b866-4818-86ae-370b51803547\camilo_negro_1_1798231021675.jpg`
- **Intentos usados:** 1 de 2 (2 de 4 en total)
- **Evaluación visual (honesta):**
  - **Aciertos:** 12 figuras completas en cuadrícula 4×3 muy bien separadas, sin líneas de cuadrícula, sin texto, sin números y sin sombras en el piso sobre fondo magenta `#FF00FF`. Identidad exacta de Camilo (afro oscuro, lentes negros rectangulares, piel, chaqueta negra de chef con ribete y botones rojos, collar con medallón plateado, delantal negro, pantalón/zapatos negros y pulseras/relojes plateados). Proporción chibi (~45 % cabeza), misma escala y altura de cabeza, pies alineados por fila, todas mirando a la derecha, una cara, dos brazos, dos piernas, sin armas ni sangre, poses 1–12 claramente diferenciadas.
  - **Defectos observados:**
    - La herramienta `generate_image` guarda la salida como `.jpg` en la carpeta de artefactos en lugar de `.png` sin pérdida en `Reports\Dispatch\pelea_arte\`, lo que introduce compresión JPEG leve en los bordes contra el fondo `#FF00FF`.
    - El trazo es de estilo pixel art chibi de alta resolución (bordes suavizados) en lugar de píxeles crudos de baja resolución (PPU = 16).

### 2. `camilo_negro_2`
- **Ruta absoluta:** `C:\Users\seba5\.gemini\antigravity-cli\brain\da452e89-b866-4818-86ae-370b51803547\camilo_negro_moves_sheet_v3_1798231139588.jpg`
- **Intentos usados:** 1 de 2 (2 de 4 en total)
- **Evaluación visual (honesta):**
  - **Aciertos:** 12 figuras completas en cuadrícula 4×3 bien separadas, sin líneas, texto, números ni sombras en el piso sobre fondo magenta `#FF00FF`. Identidad de Camilo consistente en las 12 poses, incluyendo la vista de espaldas a mitad de giro (pose 10). Sin extremidades de más ni dobles caras ni cortes.
  - **Defectos observados:**
    - Formato `.jpg` con compresión JPEG leve en bordes contra `#FF00FF` y estilo pixel art de alta resolución (mismo comportamiento de `generate_image`).
    - **Pose 3 (barrida, preparación):** apoya la rodilla trasera atrás y adelanta la pierna delantera agachado, en lugar de mantener una pierna recogida en el aire.
    - **Pose 8 (cayendo del gancho) y Pose 12 (sale volando hacia atrás):** tiene las manos abiertas por la reacción de caída/impacto en lugar de puños cerrados.
    - **Pose 11 (patada giratoria, golpe):** la pierna alcanza altura media-alta (pecho/hombro) en lugar de una patada extremadamente alta por encima de la cabeza.
