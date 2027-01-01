# Notas de Producción — Refactorización al Video #1 de TikTok (Año Nuevo · Villa del Chef)

> **Uso interno de producción**: estas métricas y comparativas **no** aparecen en el video. No inventar ni proyectar métricas futuras.

---

## 1. Ganador #1 identificado en TikTok (investigación en vivo con `/browser`, 31/12/2026)

- **Cuenta / URL**: [`@sillycatlovers1_`](https://www.tiktok.com/@sillycatlovers1_/video/7589918209696927007)
- **Métricas visibles**: **16.9M vistas · 2.8M likes · 29.8K comentarios · 315.3K guardados · 2.4M compartidos** (**85,7 % ratio compartidos/likes**)
- **Duración**: `11,0 s`, una sola escena continua con **loop perfecto** y **sin año hardcodeado** (sigue sumando vistas y compartidos en 2027).
- **Otros referentes clave analizados**:
  - `#2 @tenkeyworld` (`6.4M` vistas · `1.1M` likes · `1.1M` compartidos, `0:09`): gato en pixel art con giro cómico (ratio compartidos/likes `100 %`).
  - `#3 @e_ecarmona` (`3.3M` vistas · `629.4K` likes · `303.7K` compartidos, `0:13`): comedia en español de cena de fin de año.
  - `#5 @tamaka_uwu` (`2.7M` vistas · `408.8K` likes · `82.6K` compartidos, `0:13`): *"Feliz año nuevo tonotos"*, evergreen español.
  - `#7 @susanitovideos` (`1.2M` vistas · `198.5K` likes · **`249.8K` compartidos**, `0:20`): baile con cumbia *"El año viejo se nos va"* (ratio `126 %`).
  - `#9 @prinvi_iri` (`2.9M` vistas · `153.3K` likes · `24.4K` compartidos, `0:13`, **#1 Chile**): fuegos artificiales de Viña del Mar detrás de vaguada costera.

---

## 2. Historial propio de `@code_seba5010` (separado: promocionado vs. orgánico)

Fuente: [METRICAS_TIKTOK.md](../motor_video/METRICAS_TIKTOK.md).

- **Con promoción (no usar como meta orgánica)**: *1 · Presentación* (79 s, ~\$3.000–\$3.500 CLP) — `6.590` vistas, `2,18 s` tiempo medio, `0,1 %` finalización, `10,1 %` Chile.
- **Sin promoción (muestra orgánica = 2 videos, 330 vistas, 23 interacciones = `6,97 %`)**:
  - *2 · Teléfono* (22 s): `165` vistas, **`3,83 s` tiempo medio (`17,41 %`)**, **`4,4 %` finalización**, `0` compartidos, `97,4 %` Chile.
  - *3 · Navidad* (31 s): `165` vistas, `3,06 s` tiempo medio (`9,87 %`), `1,5 %` finalización, **`7` compartidos (`4,24 %`)**, `98,5 %` Chile.
- **Problema común**: mayor abandono en **`0:01`** en los tres videos.

---

## 3. Cómo se refactorizó el #1 a Villa del Chef (`11,0 s`, `1080×1920`, `30 fps`)

| Segundo | Estructura del #1 (`@sillycatlovers1_`) | Refactorización en **Villa del Chef** |
|---|---|---|
| `0:00 – 3:00` | Frame 0 vivo + trío con gorros/bengalas + espumante/copas + meme flotando arriba + conteo `4-3-2-1` | **Frame 0 vivo** en Plaza de Vicuña de verano (cemento gris neutro, Torre Bauer intacta, sin nieve ni gorro navideño): **Millaray, Seba y Nico** con **gorros cónicos de Año Nuevo** y **bengalas chispeando**, **espumante**, **copas**, **empanada de pino**, **Completo Italiano OVNI** flotando arriba al centro, 6 mini chibis bailando y conteo dorado **`4-3-2-1`**. |
| `3:00 – 5:20` | Explosión de fuegos + texto dorado gigante `happy new year` (sin año fijo) | **5 fuegos artificiales** + flash dorado radial + **`¡FELIZ` / `AÑO NUEVO!`** (sin año hardcodeado para ser reenviable y atemporal) + pop de corcho/burbujas + salto sincronizado del trío. |
| `5:20 – 11:00` | Giro emocional (*"Thank you for the happiest year of my life"*) con música cálida -> **loop perfecto** | **Giro emocional cálido**: *"**Gracias por el año más feliz de mi vida**"* + **corazón pixel art** latiendo suavemente + transición musical súbita a **piano eléctrico cálido, cuerdas y campanas sutiles**, cerrando listo para loop directo al `4`. |

---

## 4. Kit de publicación (replicando el motor viral del #1)

- **Caption**:
  > ¡Feliz Año Nuevo a todos! 🎆🥂 Gracias por el año más feliz de mi vida. Mándaselo a alguien especial y deja tu huella antes del 2027. #VillaDelChef #AñoNuevo #FelizAñoNuevo #PixelArt #Chile #Vicuña #IndieDevChile
- **Primer comentario fijado (truco viral del #1 para comentarios)**:
  > Deja tu huella aquí antes de que llegue el 2027 (o comenta si ya es 2027 en tu ciudad).
- **Respaldo previo**: la versión cumbiera anterior quedó preservada en [Villa_del_Chef_TikTok_Ano_Nuevo_2027_v2_cumbia.mp4](../terminado/Villa_del_Chef_TikTok_Ano_Nuevo_2027_v2_cumbia.mp4).

### Ficha pendiente para comparar a 7 días (sin inventar datos)
- **Enlace / Fecha publicación / Fecha corte (7 días)**: *(pendiente)*
- **Promoción / gasto**: *(No / $ CLP si aplica)*
- **Objetivo**: atacar el `0:01` con conteo `4-3-2-1` en Frame 0, superar retención/finalización de Teléfono (`3,83 s` / `4,4 %`) aprovechando el loop de `11 s`, y superar compartidos de Navidad (`7` / `4,24 %`) usando el giro emocional como tarjeta reenviable.
- **Vistas / Tiempo medio / % completo / Likes / Comentarios / Compartidos / Guardados**: *(pendiente)*
- **Aprendizaje**: *(pendiente)*
