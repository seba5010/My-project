# REVIEW — Tráiler maestro v1 (80,2 s, sin voz)

Fuente: `construir_trailer.py` genera `index.html` + `compositions/*.html`. Arte y clips 100 % del juego (`preparar_assets.py`).

## Estructura (guion v2 consensuado)
| Escena | Inicio | Contenido |
|---|---|---|
| hook | 0,0 | ¡HORA PUNTA! sobre Andrea enojada · tarjeta ANDREA «¡Oiga, chef! ¿Y mi pedido?» · negro «PRIMERO, LO PRIMERO…» |
| pueblo | 6,0 | calle (solo 0–2,4 s del clip, antes del letrero prohibido) + plaza · UN PUEBLO. UN LOCAL. |
| chef | 11,0 | selector real · 4 pares en paneles diagonales con saludo animado · grilla 29 amigos |
| build | 18,0 | local vacío + muebles reales cayendo · TU RESTAURANTE, TUS REGLAS · expansiones Huerto/Terraza/Taller/Mercado |
| huerto | 25,8 | 7 ingredientes reales en estallido → clip cocinando · …DIRECTO AL SARTÉN |
| cocina | 31,8 | ayudante (Belial) · pan listo · grilla 12 recetas chilenas |
| serve | 39,8 | servir, monedas, ¡Y LA PROPINA! |
| progreso | 43,4 | maestría (estrella 1) · ¡SUBE DE NIVEL! |
| phone | 47,4 | teléfono con 9 apps reales (la radio sale como «Radio») |
| rush | 51,8 | cortes rápidos 0,5–0,8 s · ¡OTRA VEZ! · ¡LA PACIENCIA SE ACABA! |
| milagro | 59,8 | pantalla Milagros (fila superior) · Tiempo Lento · chef «¡Tranqui!» · Andrea celebra |
| noche | 64,2 | Nico «Le faltan tres cristales… ¿Me ayudas a buscarlos?» · collar · AL CERRAR, EMPIEZA OTRA HISTORIA. |
| final | 72,2 | key art con logo (sin «Toca para comenzar») · 13 chibis celebrando · PRÓXIMAMENTE · PC · CELULAR · ¡SÍGUENOS! |

## Verificado
- `check`: 0 errores (runtime, layout, contraste, craft, audio OK). Avisos restantes: media local en subcomposiciones (intencional) y densidad de pistas.
- Capturas de todas las escenas revisadas a ojo.
- Sin «Vicuña», «valle», «Elqui» ni «Radio Elqui» en pantalla: rótulo «Los tres fragmentos del valle» recortado de los clips de Nico; clip de calle cortado antes del letrero «CAFÉ ELQUI»; Milagros solo fila superior (sin «Fuego Sagrado»).
- Sin voz IA. Música del juego entrando en compases fuertes; SFX del juego + whoosh/impact.
- Pixel art escalado con `image-rendering: pixelated`, factores enteros donde se pudo (chibis ×2/×3/×5, comida ×4, iconos ×4–×8).

## Pendiente / a juicio del dueño
- Muebles a escala no entera (×1,5) por tamaños de origen distintos.
- Cortes TikTok verticales (Hora punta, Del huerto a la mesa, Elige tu chef) después de aprobar este.
